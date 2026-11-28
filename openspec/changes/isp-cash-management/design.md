# Design

## Context

Proyecto nuevo (ver `proposal.md`). El enunciado fija: API REST en .NET con DDD u Onion, EF Core o Dapper, Swagger, JWT con claims cifrados, al menos un stored procedure, Serilog, eliminaciones lógicas; frontend Angular modular con rutas por módulo, protección de rutas, interceptor y menú desde la base de datos; todo dockerizado. El esquema de base de datos es un ejemplo y se puede ajustar.

Versiones disponibles en el entorno: .NET SDK 10.0 (LTS), Angular CLI 22.3, Node 26, Docker (OrbStack, Apple Silicon).

## Goals / Non-Goals

**Goals:**
- Dominio rico: las reglas de negocio (máximo 2 cajeros por caja, uso exclusivo, ciclo de vida del contrato, reglas de usuario y cliente) viven en entidades y value objects del dominio, no en controladores ni en SQL.
- Capas con dependencias hacia adentro: `Api → Application → Domain` e `Infrastructure → Application/Domain`. El dominio no depende de ningún paquete.
- Que `docker compose up` levante todo con datos de demostración, sin pasos manuales.

**Non-Goals:**
- Portal para clientes finales: los clientes no inician sesión; los registra y atiende el cajero.
- Facturación, cobro recurrente o pasarela de pagos: un pago es un registro manual del cajero.
- Alta disponibilidad, caché distribuida o refresh tokens: el token dura 8 horas (una jornada) y se renueva iniciando sesión.

## Decisions

### D1. Arquitectura del backend: DDD por capas con módulos por contexto
Solución `Backend/Viamatica.CashManagement.slnx` con:

| Proyecto | Responsabilidad | Depende de |
|---|---|---|
| `Viamatica.Domain` | Entidades, agregados, value objects, enums, excepciones de dominio, interfaces de repositorio | nada |
| `Viamatica.Application` | Casos de uso (servicios de aplicación), DTOs, validadores FluentValidation, puertos (`ICurrentUser`, `IPasswordHasher`, `IFieldEncryptor`, `ITokenService`, `IEmailSender`, `ISpreadsheetReader`, consultas de lectura) y `Result<T>` | Domain |
| `Viamatica.Infrastructure` | EF Core (SQL Server), repositorios, interceptores de auditoría y borrado lógico, Dapper para stored procedures, JWE, AES-GCM, HMAC, MailKit, MiniExcel, seed | Application, Domain |
| `Viamatica.Api` | Minimal APIs agrupadas por módulo, autenticación, Swagger, manejo global de errores, Serilog | Application, Infrastructure |
| `tests/*.Tests` | xUnit: dominio y casos de uso | — |

Dentro de cada proyecto el código se organiza por módulo (contexto delimitado): `Identity`, `Customers`, `CashManagement`, `Contracts`, `Reporting`. Alternativa descartada: un monolito modular con proyectos por módulo (≈16 proyectos), demasiado para el alcance.

### D2. Casos de uso como servicios de aplicación, sin MediatR ni AutoMapper
Un servicio por agregado (`UserService`, `ClientService`, `CashService`, `TurnService`, `AttentionService`, `ContractService`, `PaymentService`, …) con métodos que devuelven `Result`/`Result<T>`. Las lecturas paginadas se resuelven con interfaces de consulta (`IUserQueries`, `IClientQueries`, …) implementadas en Infrastructure con proyecciones de EF Core, para no cargar agregados completos al listar. El mapeo es manual. MediatR y AutoMapper pasaron a licencia comercial y no aportan aquí.

### D3. Errores: excepción de dominio para invariantes, `Result` para flujo esperado
Las entidades y value objects lanzan `DomainException` (con código) cuando se viola una invariante. Los servicios devuelven `Result` con un `Error` tipado (`Validation`, `NotFound`, `Conflict`, `Forbidden`, `Unauthorized`). La API traduce ambos a ProblemDetails (RFC 7807) con `code` y `errors` por campo. Un `IExceptionHandler` global captura lo no controlado, lo registra y devuelve 500 genérico con `traceId`.

### D4. Persistencia: EF Core 10 + SQL Server 2022; Dapper solo para stored procedures
- Nombres de tablas del esquema de ejemplo (`user`, `rol`, `userstatus`, `usercash`, `cash`, `turn`, `attention`, `attentiontype`, `attentionstatus`, `client`, `contract`, `statuscontract`, `service`, `device`, `methodpayment`, `payments`) más `usersession`, `passwordresettoken`, `menu`, `rolmenu` y `turnsequence`. Las columnas siguen el estilo del esquema: nombre de la propiedad en minúsculas (`userid`, `username`, `roleid`).
- Ajustes al esquema: `service.price` decimal(10,2) y `service.speedmbps`; `user` con `firstname`, `lastname`, `identification`, `emailhash`, `identificationhash`, `failedattempts`, `lastloginat`; `client.status`; `cash.currentuserid`/`openedat` y `rowversion`; `turn.attentiontypeid`, `turn.status`, `turn.turndate`; `attention.userid`, `startedat`, `finishedat`, `notes`; `contract.previouscontractid`; `payments.contractid`, `methodpaymentid`, `amount`, `reference`, `userid`.
- Todas las entidades llevan `createdat`, `createdby`, `updatedat`, `updatedby`, `isdeleted`, `deletedat`, `deletedby`. Un `SaveChangesInterceptor` los llena con el usuario actual y convierte cada `Delete` en borrado lógico. Un filtro global de consultas oculta lo eliminado.
- Migraciones de EF Core; la API las aplica al arrancar (con reintentos mientras SQL Server inicia) y ejecuta el seed idempotente.
- Alternativa descartada: PostgreSQL (nativo en arm64). Se eligió SQL Server por ser el par habitual de .NET; corre emulado en Apple Silicon.

### D5. Stored procedures
Scripts en `Backend/database/stored-procedures/` (fuente única), incrustados en Infrastructure y aplicados por una migración:
- `usp_turn_generate_code(@AttentionTypeId, @TurnDate, @Code OUTPUT)`: incrementa `turnsequence` (tipo, día) con `UPDLOCK, HOLDLOCK` y devuelve `AC0001`, `AC0002`, … sin duplicados aun con concurrencia.
- `usp_welcome_attended_turns(@UserId, @RoleCode, @Date)`: total de turnos atendidos en el día según rol (cajero: los suyos; gestor: los que asignó; administrador: todos).
- `usp_dashboard_indicators(@From, @To)`: varios result sets (usuarios por estado, sesiones activas/inactivas, por caja, por cajero, por gestor) leídos con Dapper `QueryMultiple`.

### D6. Seguridad
- **Contraseñas**: `PasswordHasher<T>` de ASP.NET Core Identity (PBKDF2-HMAC-SHA512, 100 000 iteraciones, sal por usuario).
- **Correo e identificación del usuario**: AES-256-GCM (nonce aleatorio por valor) mediante un `ValueConverter` de EF Core, transparente para el dominio. Para buscar y garantizar unicidad se guardan `emailhash` e `identificationhash` = HMAC-SHA256 (otra llave) del valor normalizado, como propiedades sombra que calcula el `DbContext`.
- **JWT con claims cifrados**: JWE compacto. Se firma con HMAC-SHA256 y se cifra con `A256KW` + `A256CBC-HS512` (`JsonWebTokenHandler`). Claims: `sub`, `unique_name`, `role`, `sid` (id de sesión), `jti`. `JwtBearer` valida con `TokenDecryptionKey`, y en `OnTokenValidated` se comprueba que la sesión `sid` siga activa. El frontend no lee el token: obtiene los datos del usuario de la respuesta del login y de `/api/auth/me`.
- **Recuperación de contraseña**: token aleatorio de 32 bytes, se guarda solo su SHA-256, válido 30 minutos y de un solo uso. Se envía por SMTP (Mailpit en Docker) un enlace a `{Frontend:BaseUrl}/auth/reset-password?token=…`.
- **Autorización**: políticas por rol (`ADMIN`, `GESTOR`, `CAJERO`) en los grupos de endpoints, y reglas finas (por ejemplo, "el gestor solo ve los usuarios que creó") en los casos de uso.
- Llaves y cadenas de conexión por variables de entorno; `.env.example` trae valores de desarrollo.

### D7. Uso exclusivo de la caja
`Cash` guarda `currentuserid` y `openedat` y usa `rowversion` como token de concurrencia optimista. `Cash.Open(userId)` exige que el usuario esté asignado y que la caja esté libre o retenida por una sesión ya cerrada o vencida. Si dos cajeros abren a la vez, el segundo `SaveChanges` falla por concurrencia y se responde 409. Al cerrar sesión se libera la caja del usuario.

### D8. Turnos y atenciones
`Turn` es el ticket: lo crea el gestor para una caja y un tipo de atención, y lleva el código del SP (D5) y un estado (`PEN` pendiente, `ENA` en atención, `ATE` atendido, `CAN` cancelado). `Attention` es el trámite: lo inicia el cajero con la caja abierta y un cliente, con estado (1 En atención, 2 Atendida, 3 Cancelada). Al finalizar la atención, el turno pasa a `ATE` o `CAN`. Tipos de atención sembrados: `AC` Atención al cliente, `PS` Pago de servicio, `CS` Contratación de servicio.

### D9. Contratos
`Contract` es un agregado con estados `VIG`, `SUS`, `REN` y `CAN`. Activo = `VIG` o `REN`. `ChangeService(newService)` marca el contrato actual como `SUS` y devuelve el nuevo contrato `REN` con la misma `enddate`, la misma forma de pago y `previouscontractid`. `Cancel(now)` → `CAN` con `enddate = now`. `ChangePaymentMethod(id)` solo si está activo. La duración por defecto es de 12 meses.

### D10. Carga masiva
`POST …/bulk` (multipart). `ISpreadsheetReader` (MiniExcel) lee `.xlsx` y `.csv` con encabezados. Cada fila pasa por el mismo validador y el mismo caso de uso que el alta individual. Respuesta: `{ totalRows, created, failed, errors: [{ row, message }] }`. Límite de 2 MB y 1000 filas. Los encabezados se aceptan en español (`usuario`, `correo`, …) o en inglés (`username`, `email`, …), sin importar mayúsculas ni tildes, y el `.csv` puede ir separado por coma o punto y coma. Hay plantillas de ejemplo en `Backend/samples/`.

### D11. Serilog
`UseSerilog` configurado desde `appsettings`. Destinos: consola; `logs/app-.log` (todo); `logs/audit-.log` (solo `LogCategory = Audit`); `logs/security-.log` (solo `LogCategory = Security`). Todos rotan a diario. Se usan `UseSerilogRequestLogging` y el enriquecedor de `TraceId` y usuario. El interceptor de EF Core escribe la auditoría (operación, entidad, clave, usuario, cambios campo a campo, excluyendo `password`, `email`, `identification` y los hash). El servicio de autenticación escribe el log de seguridad.

### D12. Swagger
Documento OpenAPI integrado de .NET 10 (`AddOpenApi` + `MapOpenApi`) con un transformador que agrega el esquema Bearer. La UI la sirve `Swashbuckle.AspNetCore.SwaggerUI` (solo la UI, que apunta a `/openapi/v1.json`, como en la documentación de Microsoft). Está en `/swagger`, habilitada también en Docker para la revisión.

### D13. Frontend
Angular 22 standalone, zoneless y con signals; **Angular Material 3** (MIT) con íconos Material Symbols como plantilla de diseño. Formularios reactivos con validadores propios que replican las reglas de la API.

> Revisión durante la implementación: se planeó PrimeNG 22, pero desde esa versión exige una llave de licencia comercial y, sin ella, muestra un aviso dentro de la aplicación. Se cambió a Angular Material, que mantiene el equipo de Angular y sale a la par del framework. Por eso el campo `icon` de la tabla `menu` guarda nombres de Material Symbols (`home`, `group`, `point_of_sale`…).

```
Frontend/src/app/
  core/      auth (servicio, store de sesión con signals, guards authGuard/guestGuard/roleGuard), http (interceptores api, loading y error), servicios de notificación y carga, modelos
  layout/    shell (sidebar con el menú de /api/menu, topbar con usuario y cierre de sesión)
  shared/    componentes reutilizables (encabezado de página, diálogo de carga masiva, errores de campo), validadores, pipes
  features/  auth · welcome · dashboard · users · cashes · turns · cashier · clients   (cada uno con su <feature>.routes.ts)
```
`app.routes.ts` solo referencia módulos con `loadChildren: () => import('./features/x/x.routes')`. Las rutas privadas cuelgan del shell con `canMatch: [authGuard]`, y cada feature declara `canMatch: [roleGuard]` con `data.roles`. Interceptores en orden: `apiInterceptor` (URL base, `Authorization: Bearer`, `X-Request-Id`, `Accept-Language: es`), `loadingInterceptor` (contador → barra de progreso global) y `errorInterceptor` (401 → cerrar sesión; ProblemDetails → toast). El token se guarda en `sessionStorage`.

Rutas del portal (las mismas que guarda la tabla `menu`): `/welcome`, `/dashboard`, `/users`, `/cashes`, `/turns`, `/cashier`, `/clients`, y las públicas `/auth/login`, `/auth/forgot-password`, `/auth/reset-password`.

### D14. Docker
`docker-compose.yml` en la raíz con `sqlserver` (2022, `platform: linux/amd64`, healthcheck con `sqlcmd`), `mailpit`, `api` (imagen multi-stage `sdk:10.0` → `aspnet:10.0`, puerto 8080 y volumen de logs) y `web` (multi-stage node → nginx, que sirve la SPA y hace proxy de `/api` a `api:8080`, sin CORS). Puertos del host parametrizados: `${WEB_PORT:-4200}`, `${API_PORT:-8080}`, `${DB_PORT:-1433}` y `${MAIL_UI_PORT:-8025}`.

## API contract

Base `/api`. JSON en camelCase, fechas ISO-8601 con zona. Errores en ProblemDetails `{ type, title, status, detail, code, errors?: { campo: [mensajes] }, traceId }`. Las listas paginadas reciben `?page=1&pageSize=10&search=` y devuelven `{ items, page, pageSize, totalCount, totalPages }`. Roles: `ADMIN`, `GESTOR`, `CAJERO`.

Tipos compartidos:
- `RoleDto { id:number, code:'ADMIN'|'GESTOR'|'CAJERO', name }`
- `StatusDto { code:string, description:string }`
- `UserSummaryDto { id, username, fullName }`

### Auth y catálogos
| Método | Ruta | Rol | Cuerpo → Respuesta |
|---|---|---|---|
| POST | `/auth/login` | público | `{ username, password }` → `{ accessToken, expiresAt, user: { id, username, firstName, lastName, email, role: RoleDto } }` |
| POST | `/auth/logout` | autenticado | → 204 |
| GET | `/auth/me` | autenticado | → `{ id, username, firstName, lastName, email, identification, role: RoleDto, status: StatusDto, createdAt, lastLoginAt }` |
| POST | `/auth/forgot-password` | público | `{ email }` → 202 |
| POST | `/auth/reset-password` | público | `{ token, newPassword }` → 204 |
| GET | `/menu` | autenticado | → `[{ id, title, icon, route, order }]` |
| GET | `/roles` | autenticado | → `RoleDto[]` |
| GET | `/catalogs/user-statuses` · `/catalogs/attention-types` · `/catalogs/attention-statuses` · `/catalogs/contract-statuses` | autenticado | → `StatusDto[]` (`code` es texto; en los estados de atención es el id numérico como texto) |

### Usuarios `/users`
`UserDto { id, username, firstName, lastName, fullName, email, identification, role: RoleDto, status: StatusDto, createdAt, createdBy?: UserSummaryDto, approvedBy?: UserSummaryDto, approvedAt?, lastLoginAt? }`

| Método | Ruta | Rol | Cuerpo → Respuesta |
|---|---|---|---|
| GET | `/users?page&pageSize&search&roleId&status` | ADMIN (todos), GESTOR (los que creó) | → `Paged<UserDto>` |
| GET | `/users/pending-approval` | ADMIN (todos), GESTOR (los suyos) | → `UserDto[]` |
| GET | `/users/cashiers` | ADMIN, GESTOR | → `UserDto[]` (cajeros activos) |
| GET | `/users/{id}` | ADMIN, GESTOR (si lo creó) | → `UserDto` |
| POST | `/users` | ADMIN, GESTOR | `{ username, password, email, identification, firstName, lastName, roleId }` → 201 `UserDto` |
| PUT | `/users/{id}` | ADMIN | `{ email, identification, firstName, lastName, roleId }` → `UserDto` |
| PATCH | `/users/{id}/status` | ADMIN | `{ status: 'ACT'|'INA'|'BLO' }` → 204 |
| POST | `/users/{id}/approve` · `/users/{id}/reject` | ADMIN | → 204 |
| DELETE | `/users/{id}` | ADMIN | → 204 |
| POST | `/users/bulk` | ADMIN | multipart `file` → `BulkUploadResult` |

### Clientes `/clients` (CAJERO; ADMIN solo lectura)
`ClientDto { id, firstName, lastName, fullName, identification, email, phoneNumber, address, referenceAddress, status: StatusDto, createdAt }`

| Método | Ruta | Cuerpo → Respuesta |
|---|---|---|
| GET | `/clients?page&pageSize&search&status` | → `Paged<ClientDto>` |
| GET | `/clients/{id}` · `/clients/by-identification/{identification}` | → `ClientDto` / 404 |
| POST | `/clients` | `{ firstName, lastName, identification, email, phoneNumber, address, referenceAddress }` → 201 |
| PUT | `/clients/{id}` | igual sin `identification` → `ClientDto` |
| PATCH | `/clients/{id}/status` | `{ status: 'ACT'|'INA' }` → 204 |
| DELETE | `/clients/{id}` | → 204 |
| POST | `/clients/bulk` | multipart `file` → `BulkUploadResult` |

`BulkUploadResult { totalRows, created, failed, errors: [{ row, message }] }`

### Cajas `/cashes`
`CashDto { id, description, isActive, isOpen, openedBy?: UserSummaryDto, openedAt?, assignedUsers: UserSummaryDto[] }`

| Método | Ruta | Rol | Cuerpo → Respuesta |
|---|---|---|---|
| GET | `/cashes` | ADMIN, GESTOR | → `CashDto[]` |
| GET | `/cashes/mine` | CAJERO | → `CashDto[]` (cajas asignadas) |
| GET | `/cashes/{id}` | ADMIN, GESTOR, CAJERO | → `CashDto` |
| POST | `/cashes` | ADMIN, GESTOR | `{ description }` → 201 |
| PUT | `/cashes/{id}` | ADMIN, GESTOR | `{ description, isActive }` → `CashDto` |
| DELETE | `/cashes/{id}` | ADMIN, GESTOR | → 204 |
| POST | `/cashes/{id}/users` | GESTOR, ADMIN | `{ userId }` → `CashDto` |
| DELETE | `/cashes/{id}/users/{userId}` | GESTOR, ADMIN | → `CashDto` |
| POST | `/cashes/{id}/open` · `/cashes/{id}/close` | CAJERO | → `CashDto` |

### Turnos `/turns` y atenciones `/attentions`
`TurnDto { id, code, createdAt, cash: { id, description }, attentionType: StatusDto, status: StatusDto, assignedBy: UserSummaryDto }`
`AttentionDto { id, turn: TurnDto, client: { id, fullName, identification }, attentionType: StatusDto, status: StatusDto, cashier: UserSummaryDto, startedAt, finishedAt?, notes? }`

| Método | Ruta | Rol | Cuerpo → Respuesta |
|---|---|---|---|
| GET | `/turns?page&pageSize&cashId&date&status` | ADMIN, GESTOR | → `Paged<TurnDto>` |
| GET | `/turns/queue` | CAJERO | → `TurnDto[]` (pendientes de su caja abierta) |
| GET | `/turns/{id}` | autenticado | → `TurnDto` |
| POST | `/turns` | GESTOR | `{ cashId, attentionTypeCode }` → 201 `TurnDto` |
| PUT | `/turns/{id}` | GESTOR | `{ cashId }` → `TurnDto` |
| DELETE | `/turns/{id}` | GESTOR | → 204 |
| GET | `/attentions?page&pageSize&date` | ADMIN (todas), CAJERO (las suyas) | → `Paged<AttentionDto>` |
| GET | `/attentions/current` | CAJERO | → `AttentionDto` / 204 |
| POST | `/attentions` | CAJERO | `{ turnId, clientId }` → 201 `AttentionDto` |
| POST | `/attentions/{id}/finish` | CAJERO | `{ attended: boolean, notes? }` → `AttentionDto` |

### Servicios, formas de pago, contratos y pagos
`ServiceDto { id, name, description, speedMbps, price, devices: string[] }` · `PaymentMethodDto { id, description }`
`ContractDto { id, client: { id, fullName, identification }, service: { id, name, speedMbps, price }, paymentMethod: PaymentMethodDto, status: StatusDto, startDate, endDate, previousContractId? }`
`PaymentDto { id, paymentDate, amount, reference?, contractId, client: { id, fullName, identification }, serviceName, paymentMethod: PaymentMethodDto, cashier: UserSummaryDto }`

| Método | Ruta | Rol | Cuerpo → Respuesta |
|---|---|---|---|
| GET | `/services` · `/services/{id}` | autenticado | → `ServiceDto[]` / `ServiceDto` |
| POST/PUT/DELETE | `/services[/{id}]` | ADMIN | `{ name, description, speedMbps, price, devices }` |
| GET | `/payment-methods` | autenticado | → `PaymentMethodDto[]` |
| POST/PUT/DELETE | `/payment-methods[/{id}]` | ADMIN | `{ description }` |
| GET | `/contracts?page&pageSize&clientId&status` · `/contracts/{id}` | CAJERO, ADMIN | → `Paged<ContractDto>` / `ContractDto` |
| POST | `/contracts` | CAJERO | `{ clientId, serviceId, paymentMethodId }` → 201 |
| POST | `/contracts/{id}/change-service` | CAJERO | `{ serviceId }` → 201 `ContractDto` (el nuevo `REN`) |
| POST | `/contracts/{id}/change-payment-method` | CAJERO | `{ paymentMethodId }` → `ContractDto` |
| POST | `/contracts/{id}/cancel` | CAJERO | → `ContractDto` |
| DELETE | `/contracts/{id}` | ADMIN | → 204 |
| GET | `/payments?page&pageSize&clientId&contractId` · `/payments/{id}` | CAJERO, ADMIN | → `Paged<PaymentDto>` / `PaymentDto` |
| POST | `/payments` | CAJERO | `{ contractId, amount, paymentMethodId?, reference? }` → 201 |
| DELETE | `/payments/{id}` | ADMIN | → 204 |

### Reportes `/reports`
| Método | Ruta | Rol | Respuesta |
|---|---|---|---|
| GET | `/reports/welcome` | autenticado | `{ user: { id, username, firstName, lastName, email, role: RoleDto, lastLoginAt }, attendedTurnsToday, pendingApprovalUsers: UserDto[] }` |
| GET | `/reports/dashboard?from=YYYY-MM-DD&to=YYYY-MM-DD` | ADMIN | `{ from, to, users: { total, active, inactive, blocked, pending, withActiveSession, withoutActiveSession }, cashes: [{ cashId, description, isActive, isOpen, turnsCreated, turnsAttended, turnsCancelled }], cashiers: [{ userId, username, fullName, attentions, attended, cancelled }], gestors: [{ userId, username, fullName, turnsAssigned, turnsAttended }] }` |

## Datos de demostración (seed)
- Usuarios: `admin001` / `Admin1234` (ADMIN), `gestor01` / `Gestor123` (GESTOR), `cajero01` y `cajero02` / `Cajero123` (CAJERO, asignados a "Caja 1").
- Catálogos: estados de usuario, contrato y atención; tipos de atención `AC`, `PS`, `CS`; formas de pago (Efectivo, Tarjeta de crédito, Débito bancario, Transferencia); servicios Fibra 100/300/600 con equipos; cajas "Caja 1", "Caja 2" y "Caja 3"; menú por rol.

## Risks / Trade-offs

- [SQL Server amd64 emulado en Apple Silicon: arranque lento] → healthcheck con `start_period` amplio y reintentos de conexión en la API.
- [Llaves de desarrollo en `.env.example`] → se documenta que en producción se reemplazan por secretos; la API falla al arrancar si faltan.
- [El HMAC de búsqueda permite saber si dos usuarios comparten correo] → es lo que pide la unicidad; usa una llave distinta de la de cifrado.
- [Si alguien cambia la llave AES, los datos cifrados quedan ilegibles] → la llave se fija por entorno y no hay rotación en este alcance.
- [El token en `sessionStorage` es accesible para un XSS] → Angular escapa las plantillas, no se usa `innerHTML` y los tokens duran poco. Una cookie HttpOnly queda como mejora.
- [La auditoría en archivos no se puede consultar desde la UI] → fuera de alcance; los archivos JSON se pueden enviar a Seq/ELK.

## Migration Plan

Proyecto nuevo: `docker compose up -d --build` crea la base, aplica las migraciones (incluidos los stored procedures) y siembra los datos. Para revertir, `docker compose down -v`.
