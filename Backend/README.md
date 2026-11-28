# Backend: API de gestión de caja (.NET 10, DDD)

API REST de un proveedor de internet: usuarios, clientes, cajas, turnos, atenciones, servicios, contratos y pagos. Sigue un diseño orientado al dominio (DDD) en capas, con dependencias hacia el centro.

## Stack

| | |
|---|---|
| Plataforma | .NET 10 (LTS), ASP.NET Core Minimal APIs |
| Persistencia | EF Core 10 + SQL Server 2022 (escrituras y lecturas), Dapper (stored procedures) |
| Validación | Value objects del dominio, reutilizados en validadores de FluentValidation |
| Seguridad | JWT firmado y **cifrado (JWE)**, AES-256-GCM e índices HMAC para datos sensibles, PBKDF2 para contraseñas |
| Documentación | OpenAPI integrado de .NET 10 + Swagger UI en `/swagger` |
| Logs | Serilog: consola y archivos diarios `app`, `audit` y `security` |
| Correo | MailKit (Mailpit en Docker) |
| Carga masiva | MiniExcel (`.xlsx` y `.csv`) |
| Pruebas | xUnit v3, NSubstitute, EF Core InMemory |

## Arquitectura

```
Viamatica.Api ──────────────► Viamatica.Application ──► Viamatica.Domain
      │                              ▲                        ▲
      └──► Viamatica.Infrastructure ─┴────────────────────────┘
```

| Proyecto | Responsabilidad | Depende de |
|---|---|---|
| `src/Viamatica.Domain` | Agregados, entidades, value objects, reglas de negocio, interfaces de repositorio. **Sin dependencias externas.** | — |
| `src/Viamatica.Application` | Casos de uso (servicios de aplicación), DTOs, validadores, puertos (`ICurrentUser`, `IClock`, `ITokenService`, `IEmailSender`, consultas de lectura) y `Result<T>`. | Domain |
| `src/Viamatica.Infrastructure` | EF Core (configuraciones, migraciones, repositorios, consultas), interceptor de auditoría y borrado lógico, stored procedures con Dapper, cifrado, JWE, SMTP, Excel/CSV, seed. | Application, Domain |
| `src/Viamatica.Api` | Endpoints por módulo, autenticación y autorización, ProblemDetails, Swagger, Serilog, rate limiting. | Application, Infrastructure |
| `tests/*` | Pruebas del dominio, de los casos de uso y de la infraestructura. | — |

Dentro de cada proyecto, el código se agrupa por **módulo** (contexto delimitado):

| Módulo | Agregados | Endpoints |
|---|---|---|
| `Identity` | `User`, `UserSession`, `PasswordResetToken`, `Role`, `MenuItem` | `/api/auth`, `/api/users`, `/api/menu`, `/api/roles`, `/api/catalogs` |
| `Customers` | `Client` | `/api/clients` |
| `CashManagement` | `Cash` (con `UserCash`), `Turn`, `Attention` | `/api/cashes`, `/api/turns`, `/api/attentions` |
| `Contracts` | `Service` (con `Device`), `PaymentMethod`, `Contract`, `Payment` | `/api/services`, `/api/payment-methods`, `/api/contracts`, `/api/payments` |
| `Reporting` | — (consultas con stored procedures) | `/api/reports` |

### Decisiones de diseño

- **Reglas en el dominio.** Ejemplos:
  - `Cash.AssignUser` impide un tercer cajero.
  - `Cash.Open` impide que dos cajeros operen la misma caja.
  - `Contract.ChangeService` deja el contrato en `SUS` y devuelve uno nuevo `REN` con la misma fecha fin.
  - `User.Create` decide si el usuario queda activo (lo creó un administrador) o pendiente (lo creó un gestor).
  - `User.RegisterFailedLogin` bloquea al tercer intento fallido.
- **Value objects** (`Username`, `EmailAddress`, `Identification`, `PhoneNumber`, `AddressLine`, `PersonName`, `TurnCode`) son la **única fuente** de cada regla del enunciado. Los validadores de FluentValidation los reutilizan con `.Satisfies(Username.Validate)`, así que la API responde todos los errores por campo antes de tocar la base.
- **`Result<T>` para lo esperado, `DomainException` para las invariantes.** La API traduce ambos a ProblemDetails (RFC 7807) con `code`, `errors` por campo y `traceId`.
- **Lecturas separadas de escrituras (CQRS ligero).**
  - Escritura: los repositorios cargan agregados completos.
  - Lectura: las consultas (`IUserQueries`, `IContractQueries`…) proyectan directamente a DTOs con `AsNoTracking`.
- **Sin MediatR ni AutoMapper.** Ambos pasaron a licencia comercial, y un servicio de aplicación por agregado con mapeo explícito es más simple de leer.
- **Reloj del negocio (`IClock`)** en `America/Guayaquil`: define qué es "hoy" para los códigos de turno y los indicadores, sin depender de la zona horaria del servidor.

## Modelo de datos

Se mantienen los nombres del esquema del enunciado: tablas `user`, `rol`, `userstatus`, `usercash`, `cash`, `turn`, `attention`, `attentiontype`, `attentionstatus`, `client`, `contract`, `statuscontract`, `service`, `device`, `methodpayment` y `payments`, y columnas como `userid`, `rol_rolid`, `userstatus_statusid`, `usercreate`, `userapproval`, `dateapproval`, `cash_cashid`, `turn_turnid`, `client_clientid`… Ajustes, como permite el enunciado:

| Cambio | Motivo |
|---|---|
| `service.price` como `decimal(10,2)` y nueva `service.speedmbps` | Precio numérico y velocidad (requisito de servicios). |
| `user`: `firstname`, `lastname`, `identification`, `emailhash`, `identificationhash`, `failedloginattempts`, `lastloginat` | Datos del usuario, cifrado con búsqueda, bloqueo e indicadores. |
| `client.status` | Activar o inactivar clientes. |
| `cash.active` como `bit`, más `currentuserid`, `openedat` y `rowversion` | Uso exclusivo de la caja con concurrencia optimista. |
| `usercash.usercashid` como clave subrogada | Permite la eliminación lógica de la asignación y reasignar al mismo cajero. |
| `turn`: `attentiontype_attentiontypeid`, `status`, `turndate` | El código depende del tipo de atención y la secuencia es diaria. |
| `attention`: `userid` (cajero), `startedat`, `finishedat`, `notes` | Quién y cuándo atendió. |
| `contract.previouscontractid` | Trazabilidad del cambio de servicio (SUS → REN). |
| `payments`: `contract_contractid`, `methodpayment_methodpaymentid`, `amount`, `reference`, `userid` | Un pago corresponde a un contrato y tiene un monto. |
| Nuevas `usersession`, `passwordresettoken`, `menu`, `rolmenu` y `turnsequence` | Sesiones activas, recuperación de contraseña, menú por rol y secuencia de turnos. |
| En todas: `createdat`, `createdby`, `updatedat`, `updatedby`, `isdeleted`, `deletedat`, `deletedby` | Auditoría y **eliminaciones lógicas** (filtro global de EF Core; un `DELETE` nunca borra filas). |

Las migraciones están en `src/Viamatica.Infrastructure/Persistence/Migrations`. La API las aplica al arrancar, con reintentos mientras SQL Server inicia, y luego siembra los datos de demostración.

## Stored procedures

Los scripts están en [`database/stored-procedures/`](database/stored-procedures/). Esa carpeta es la fuente única: se incrustan en la DLL y los aplica la migración `StoredProcedures`.

| Procedimiento | Uso |
|---|---|
| `usp_turn_generate_code` | Genera el código del turno (`AC0001`, `PS0001`…): 2 letras del tipo de atención y 4 dígitos secuenciales por tipo y por día. Usa `UPDLOCK, HOLDLOCK` para no repetir códigos con creaciones simultáneas. |
| `usp_welcome_attended_turns` | Turnos atendidos en el día según el rol: los del cajero, los asignados por el gestor o todos para el administrador. |
| `usp_dashboard_indicators` | 4 result sets para el dashboard: usuarios por estado y sesión, por caja, por cajero y por gestor, con filtro de fechas. Se leen con Dapper `QueryMultiple`. |

## Seguridad

- **JWT con claims cifrados (JWE).** El token se firma con HS256 y se cifra con `A256KW` + `A256CBC-HS512`, así que sin la llave del servidor sus claims (`sub`, `role`, `sid`…) no se pueden leer. Además, cada petición comprueba que la sesión (`sid`) siga activa: cerrar sesión, inactivar al usuario o restablecer la contraseña invalida el token al instante.
- **Datos sensibles.**
  - La contraseña se guarda con un hash PBKDF2 (ASP.NET Core Identity, 100 000 iteraciones y sal).
  - El correo y la identificación del usuario se cifran con AES-256-GCM, de forma transparente mediante un `ValueConverter`.
  - Para buscar y garantizar unicidad sin descifrar, se guardan sus HMAC-SHA256 (`emailhash`, `identificationhash`) con otra llave.
- **Bloqueo y recuperación.**
  - El tercer intento fallido bloquea la cuenta.
  - La recuperación envía un enlace de un solo uso (válido 30 minutos) y responde igual exista o no el correo.
  - Login y recuperación tienen *rate limiting*.
- **Autorización por rol** en los grupos de endpoints (`ADMIN`, `GESTOR`, `CAJERO`) y por alcance en los casos de uso (por ejemplo, el gestor solo ve los usuarios que creó).

## Logs (Serilog)

| Archivo | Contenido |
|---|---|
| `logs/app-AAAAMMDD.log` | Todo: peticiones HTTP, errores con traza y alertas (403, 409, tokens rechazados). |
| `logs/audit-AAAAMMDD.log` | Cada **alta, cambio y baja** (incluidas las lógicas): operación, entidad, id, usuario y campos con su valor anterior y nuevo. Oculta contraseñas, hashes, tokens y los datos cifrados. |
| `logs/security-AAAAMMDD.log` | **Inicios de sesión** exitosos y fallidos, bloqueos, cierres de sesión, recuperación de contraseña y accesos denegados, con IP. |

En Docker se guardan en el volumen `api-logs`:

```bash
docker compose exec api ls /app/logs
docker compose cp api:/app/logs ./logs
```

## Ejecución

### Con Docker (recomendado)

Desde la raíz del repositorio:

```bash
docker compose up -d --build
```

- API en http://localhost:8080
- Swagger en http://localhost:8080/swagger

### Local

Requiere el SDK de .NET 10 y un SQL Server. Por ejemplo, solo el contenedor del compose: `docker compose up -d sqlserver`.

```bash
cd Backend
dotnet tool restore
dotnet run --project src/Viamatica.Api        # http://localhost:8080 (perfil http)
```

`appsettings.Development.json` trae llaves solo de desarrollo. La cadena de conexión por defecto apunta a `localhost,1433` con el usuario `sa`; si usas otro puerto, cámbiala con `ConnectionStrings__Default`.

### Configuración

| Clave (variable de entorno) | Descripción |
|---|---|
| `ConnectionStrings__Default` | Cadena de conexión de SQL Server. |
| `Jwt__SigningKey`, `Jwt__EncryptionKey` | Llaves de firma y cifrado del token (Base64, 32 bytes). **Obligatorias**: la API no arranca sin ellas. |
| `Encryption__DataKey`, `Encryption__BlindIndexKey` | Llaves AES y HMAC de los datos sensibles (Base64, 32 bytes). **Obligatorias.** |
| `Jwt__LifetimeMinutes` | Duración de la sesión (por defecto 480, una jornada). |
| `Smtp__Host`, `Smtp__Port` | Servidor de correo (Mailpit en Docker). |
| `Portal__BaseUrl` | URL del portal usada en el enlace de recuperación. |
| `Cors__AllowedOrigins__0` | Origen permitido para desarrollo. En Docker no hace falta: nginx hace de proxy. |
| `Clock__TimeZone` | Zona horaria del negocio (por defecto `America/Guayaquil`). |
| `Logging__Directory` | Carpeta de los logs. |

Para generar llaves: `openssl rand -base64 32`.

## Datos de demostración

| Usuario | Contraseña | Rol |
|---|---|---|
| `admin001` | `Admin1234` | Administrador |
| `gestor01` | `Gestor123` | Gestor |
| `cajero01` | `Cajero123` | Cajero (Caja 1) |
| `cajero02` | `Cajero123` | Cajero (Caja 1) |

El seed también crea:

- Cajas 1 a 3.
- Servicios Fibra 100, 300 y 600 con sus equipos.
- 4 formas de pago.
- 3 clientes.
- Catálogos: estados, tipos de atención `AC`, `PS` y `CS`, y el menú por rol.

## Carga masiva

`POST /api/users/bulk` (administrador) y `POST /api/clients/bulk` (cajero), con `multipart/form-data` y el campo `file`:

- Se aceptan `.xlsx` y `.csv`, este último separado por coma o punto y coma; máximo 2 MB y 1000 filas.
- Los encabezados pueden estar en español o en inglés.
- Cada fila se valida con las mismas reglas del alta individual. Las válidas se crean y las inválidas vuelven con el número de fila y el motivo.

Hay ejemplos en [`samples/`](samples/), con filas válidas e inválidas.

| Archivo | Columnas |
|---|---|
| Usuarios | `usuario`, `contrasena`, `correo`, `identificacion`, `nombres`, `apellidos`, `rol` (`GESTOR` o `CAJERO`) |
| Clientes | `nombres`, `apellidos`, `identificacion`, `correo`, `telefono`, `direccion`, `referencia` |

## Pruebas

```bash
cd Backend
dotnet test
```

Hay 85 pruebas:

- **Dominio:** reglas de usuario, contraseña, cliente, caja (máximo 2 cajeros y uso exclusivo), turnos y ciclo de vida del contrato.
- **Casos de uso:** bloqueo al tercer intento, permisos del gestor, duplicados, carga masiva, cambio de servicio y código de turno.
- **Infraestructura:** cifrado AES-GCM, índice ciego, hash de contraseñas, JWE ilegible sin la llave e interceptor de borrado lógico.

## Postman

[`postman/`](postman/) tiene la colección (CRUD de cada tabla, registro de usuarios, login, reportes y escenarios de error) y su entorno. Ejecútala en orden: cada carpeta usa los ids que guarda la anterior.

```bash
npx newman run Backend/postman/Viamatica.postman_collection.json \
  -e Backend/postman/Viamatica.postman_environment.json --working-dir Backend
```
