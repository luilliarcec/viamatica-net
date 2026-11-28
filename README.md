# Viamatica: prueba técnica .NET Core + Angular

Sistema de **gestión de caja** de un proveedor de internet. Los administradores crean gestores y cajeros. Los gestores asignan cajeros a las cajas y turnos a cada caja. Los cajeros atienden los turnos y registran clientes, contratos, pagos, cambios de servicio o de forma de pago y cancelaciones.

| Carpeta | Contenido |
|---|---|
| [`Backend/`](Backend/) | API REST en .NET 10 con DDD por capas, EF Core + SQL Server, JWT cifrado (JWE), stored procedures, Serilog, pruebas y colección de Postman. [README](Backend/README.md) |
| [`Frontend/`](Frontend/) | Portal en Angular 22 modular: rutas por módulo con `loadChildren`, guards por rol, interceptores y Angular Material. [README](Frontend/README.md) |
| [`openspec/`](openspec/) | Especificación del sistema con OpenSpec: propuesta, specs con escenarios, diseño (incluye el contrato de la API) y tareas. |
| [`AI/`](AI/) | Skills y prompts usados con el agente de IA, y el flujo de trabajo seguido. |
| [`docs/screenshots/`](docs/screenshots/) | Capturas del portal funcionando contra la API. |

## Inicio rápido

Requisito: Docker con Compose.

```bash
docker compose up -d --build
```

| Servicio | URL |
|---|---|
| Portal (Angular + nginx) | http://localhost:4200 |
| API + Swagger | http://localhost:8080/swagger |
| Correos de recuperación (Mailpit) | http://localhost:8025 |
| SQL Server | `localhost,1433`, usuario `sa`, contraseña `Viamatica#2026` |

La primera vez la API espera a SQL Server, aplica las migraciones (incluidos los stored procedures) y carga los datos de demostración. Para cambiar puertos o llaves, copia `.env.example` como `.env`. Para borrar todo: `docker compose down -v`.

En Apple Silicon, la imagen de SQL Server corre emulada (amd64) y tarda un poco más en arrancar.

### Usuarios de demostración

| Usuario | Contraseña | Rol | Qué puede hacer |
|---|---|---|---|
| `admin001` | `Admin1234` | Administrador | Dashboard, usuarios (alta, edición, estado, aprobación, carga masiva) y cajas |
| `gestor01` | `Gestor123` | Gestor | Usuarios (quedan pendientes de aprobación), asignación de cajeros a cajas y turnos |
| `cajero01` | `Cajero123` | Cajero | Procesos de caja (abrir caja, atender turnos, contratos, pagos) y clientes |
| `cajero02` | `Cajero123` | Cajero | Comparte la Caja 1 con `cajero01`: no pueden tenerla abierta al mismo tiempo |

## Cumplimiento del enunciado

### Backend

| Requisito | Dónde |
|---|---|
| CRUD de usuarios: el administrador crea activos; el gestor crea pendientes de aprobación | `User.Create` / `User.Approve` en el dominio, `/api/users` |
| Nombre de usuario de 8 a 20 caracteres, letras y al menos un número, sin especiales, no duplicado | Value object `Username` y verificación de unicidad (también contra eliminados) |
| Contraseña de 8 a 30 caracteres, con número y mayúscula | `PasswordPolicy` |
| Contraseña, identificación y correo encriptados en la base | Hash PBKDF2 para la contraseña; AES-256-GCM e índice HMAC para correo e identificación |
| CRUD de clientes: identificación de 10 a 13 dígitos, dirección y referencia de 20 a 100 caracteres, teléfono de 10 dígitos que empieza con 09 | Value objects `Identification`, `AddressLine`, `PhoneNumber`; `/api/clients` |
| Turnos con código de 2 letras y 4 números según el tipo de atención (AC0001, PS0001) | `TurnCode` y el stored procedure `usp_turn_generate_code` |
| Contratos: cambio de servicio (VIG → SUS, nuevo REN con la misma fecha fin), cancelación (estado y fecha fin) y cambio de forma de pago | Agregado `Contract`; `/api/contracts/{id}/change-service`, `/cancel`, `/change-payment-method` |
| Máximo 2 cajeros por caja, que no pueden operarla al mismo tiempo | `Cash.AssignUser` y `Cash.Open` con concurrencia optimista e índice único |
| DDD / Onion | `Domain` → `Application` → `Infrastructure` / `Api` |
| Eliminaciones lógicas | Interceptor de EF Core y filtro global (`isdeleted`) |
| Swagger | `/swagger` (OpenAPI de .NET 10 con esquema Bearer) |
| Entity Framework o Dapper | EF Core 10 para el modelo y Dapper para los stored procedures |
| JWT con claims encriptadas | JWE `A256KW` + `A256CBC-HS512`, con validación de sesión activa |
| Stored procedures (al menos 1) | 3, en [`Backend/database/stored-procedures/`](Backend/database/stored-procedures/) |

### Frontend

| Requisito | Dónde |
|---|---|
| Login con recuperación de contraseña y validación previa | Módulo `auth` (login, olvido y restablecimiento por correo) |
| Bienvenida con los datos del usuario y los turnos atendidos hoy por rol; pendientes de aprobación para el gestor | Módulo `welcome` + `GET /api/reports/welcome` |
| Dashboard del administrador: usuarios (sesión activa o inactiva, bloqueados…), cajas, cajeros y gestores con filtro de fechas | Módulo `dashboard` + `usp_dashboard_indicators` |
| Administración de usuarios: edición, estado y carga masiva (.xlsx/.csv) | Módulo `users` |
| Asignación de turnos del gestor | Módulos `turns` y `cashes` |
| Procesos de caja y mantenimiento de clientes (solo cajero), con carga masiva | Módulos `cashier` y `clients` |
| Menú cargado desde la base de datos según el rol, en un sidebar | Tablas `menu` y `rolmenu` + `GET /api/menu` |
| Desarrollo modularizado, rutas que llaman a los módulos y protección de rutas | `loadChildren` por feature, `authGuard`, `roleGuard` y `guestGuard` |
| Interceptor que adjunta el JWT y las cabeceras | `apiInterceptor` (Bearer, `X-Request-Id`, `Accept-Language`), más `loadingInterceptor` y `errorInterceptor` |
| Mensajes de error y éxito, indicador de carga y plantilla de diseño | Snackbars, barra de progreso global y Angular Material 3 |

### Entrega

| Requisito | Dónde |
|---|---|
| Backend y frontend dockerizados y comunicados | [`docker-compose.yml`](docker-compose.yml): nginx hace de proxy de `/api` hacia la API |
| Serilog para altas, cambios y bajas | `logs/audit-*.log` (interceptor de auditoría) |
| Serilog para errores, alertas e inicios de sesión | `logs/app-*.log` y `logs/security-*.log` |
| Skills y prompts usados con IA | [`AI/`](AI/) |
| Estructura Backend / Frontend y README de cada proyecto | [`Backend/README.md`](Backend/README.md), [`Frontend/README.md`](Frontend/README.md) |
| Script de los stored procedures | [`Backend/database/stored-procedures/`](Backend/database/stored-procedures/) |
| Postman con el CRUD de cada tabla, registro de usuarios y login | [`Backend/postman/`](Backend/postman/) |

## Verificación realizada

- **Backend:** `dotnet test` con 85 pruebas (dominio, casos de uso e infraestructura) y compilación con warnings como errores.
- **Frontend:** `ng build` y `ng test` con 58 pruebas (guards, interceptores, validadores, login y shell).
- **Integración:** colección de Postman ejecutada con Newman contra `docker compose`, a través del proxy de nginx: 91 peticiones y 106 aserciones, incluidos los casos de error (400, 401, 403 y 409).
- **Portal:** navegado en un navegador contra la API en Docker. Se probó el login con validación, la bienvenida, el dashboard, los usuarios, el menú desde la base, la redirección de un cajero que intenta entrar al dashboard y la apertura de caja con la cola de turnos.

<p>
  <img src="docs/screenshots/03-dashboard.png" width="49%" alt="Dashboard del administrador">
  <img src="docs/screenshots/06-procesos-de-caja.png" width="49%" alt="Procesos de caja del cajero">
</p>
