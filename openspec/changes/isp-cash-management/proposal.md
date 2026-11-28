# Proposal

## Why

Una empresa proveedora de internet necesita gestionar sus cajas de atención: quién opera cada caja, qué turnos se atienden y qué trámites se hacen sobre los contratos de sus clientes (contratar, pagar, cambiar servicio o forma de pago, cancelar). Hoy no existe sistema, y la prueba técnica de Viamatica pide construirlo de cero: una API REST en .NET con DDD y un frontend Angular modular, ambos dockerizados.

## What Changes

- Nueva API REST (.NET 10, DDD por capas: Domain, Application, Infrastructure, Api) con Swagger, JWT con claims cifrados (JWE), EF Core sobre SQL Server, eliminaciones lógicas, stored procedures y Serilog (auditoría de altas/cambios/bajas, errores, alertas e inicios de sesión).
- Nuevo frontend Angular 22 modular: login con recuperación de contraseña, bienvenida por rol, dashboard de administrador, administración de usuarios con carga masiva, asignación de cajas y turnos (gestor), procesos de caja y mantenimiento de clientes con carga masiva (cajero). El menú se carga desde la base de datos según el rol.
- Modelo de datos basado en el esquema de ejemplo, con los ajustes necesarios: precio decimal, velocidad del servicio, identificación del usuario, sesiones de usuario, menú por rol, montos y contrato en los pagos, tipo de atención en el turno y campos de auditoría y borrado lógico.
- Entrega: `docker compose` con SQL Server, API, frontend (nginx que hace de proxy a la API) y Mailpit para los correos de recuperación de contraseña; scripts SQL de los stored procedures; colección de Postman; README por proyecto; carpeta `AI/` con skills y prompts usados.

## Capabilities

### New Capabilities

- `identity/authentication`: inicio y cierre de sesión con JWT cifrado, sesiones activas, bloqueo por intentos fallidos y recuperación de contraseña por correo.
- `identity/user-management`: alta, edición, aprobación, cambio de estado, baja lógica y carga masiva de usuarios administradores, gestores y cajeros, con sus reglas de validación y cifrado.
- `identity/role-menu`: menú de navegación almacenado en base de datos y filtrado por rol.
- `customers/client-management`: registro único de clientes por identificación, búsqueda, edición, cambio de estado, baja lógica y carga masiva.
- `cash/cash-operations`: cajas, asignación de hasta dos cajeros por caja y uso exclusivo de la caja por un solo cajero a la vez.
- `cash/turn-management`: creación de turnos por caja con código según el tipo de atención y registro de las atenciones del cajero.
- `contracts/service-catalog`: catálogo de servicios de internet (equipos, velocidad, precio) y formas de pago.
- `contracts/contract-lifecycle`: contratación, cambio de servicio, cambio de forma de pago, cancelación y pagos.
- `reporting/indicators`: resumen de bienvenida por rol e indicadores del dashboard de administrador con filtro de fechas.
- `platform/audit-logging`: registro estructurado de altas, cambios y bajas, errores, alertas e inicios de sesión.
- `web/portal-shell`: comportamiento transversal del frontend (rutas protegidas por rol y cargadas por módulo, interceptor HTTP, mensajes de éxito y error, indicador de carga).

### Modified Capabilities

Ninguna: el proyecto parte de cero.

## Impact

- Código nuevo en `Backend/` (solución .NET con 4 proyectos y pruebas) y `Frontend/` (aplicación Angular).
- Dependencias nuevas: EF Core SQL Server, JWT Bearer, Serilog, FluentValidation, MailKit, MiniExcel, Swagger UI; en el frontend, Angular Material (se descartó PrimeNG por su licencia comercial desde la v22; ver D13 en `design.md`).
- Infraestructura: imagen `mcr.microsoft.com/mssql/server:2022-latest` (amd64; en Apple Silicon corre emulada), nginx y Mailpit.
- Seguridad: llaves de firma y cifrado del JWT, llave AES de cifrado de datos y llave HMAC de índices ciegos, todas por variables de entorno (con valores de desarrollo en `.env.example`).
