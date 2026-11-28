# Tasks

## 1. Estructura base

- [ ] 1.1 Crear la solución `Backend/Viamatica.CashManagement.slnx` con Domain, Application, Infrastructure, Api y los proyectos de pruebas, con referencias según D1; verificar con `dotnet build`
- [ ] 1.2 Agregar `Directory.Build.props` (net10.0, nullable, analizadores, warnings como errores) y `Directory.Packages.props` (versiones centralizadas); verificar con `dotnet build`
- [ ] 1.3 Crear el workspace Angular 22 en `Frontend/` con PrimeNG, Aura y primeicons; verificar con `ng build`

## 2. Dominio

- [ ] 2.1 Base común: `Entity`, `AuditableEntity` (auditoría y borrado lógico), `DomainException`, `IUnitOfWork`, `IRepository<T>`; verificar compilación
- [ ] 2.2 Identity: `User` (alta por rol, aprobación, estados, intentos fallidos), value objects `Username`, `Password` (regla), `Email`, `PersonName`, `UserIdentification`, `UserSession`, `PasswordResetToken`, `Role`, `MenuItem`; verificar con pruebas de las reglas de usuario y contraseña
- [ ] 2.3 Customers: `Client` con `ClientIdentification`, `PhoneNumber`, `Address` y estado; verificar con pruebas de las reglas del cliente
- [ ] 2.4 CashManagement: `Cash` (máximo 2 cajeros, abrir y cerrar exclusivo), `Turn` (estados, `TurnCode`), `Attention`; verificar con pruebas de máximo 2 cajeros, uso exclusivo y formato del código
- [ ] 2.5 Contracts: `Service` + `Device`, `PaymentMethod`, `Contract` (cambio de servicio, cancelación, cambio de forma de pago), `Payment`; verificar con pruebas del ciclo de vida del contrato

## 3. Persistencia e infraestructura

- [ ] 3.1 `AppDbContext`, configuraciones por entidad con los nombres de D4, filtros de borrado lógico y propiedades sombra de hash; verificar que la migración inicial se genera
- [ ] 3.2 Interceptor de auditoría y borrado lógico que escribe en el log `Audit`; verificar con una prueba de integración en memoria que un `Remove` queda como `isdeleted = 1`
- [ ] 3.3 Stored procedures en `Backend/database/stored-procedures/` aplicados por migración; verificar ejecutándolos en SQL Server
- [ ] 3.4 Seguridad: `AesGcmFieldEncryptor`, `HmacBlindIndexer`, `IdentityPasswordHasher`, `JweTokenService`; verificar con pruebas de ida y vuelta y de que el token no es legible sin la llave
- [ ] 3.5 Repositorios, consultas de lectura (EF Core y Dapper), `SmtpEmailSender` (MailKit), `MiniExcelSpreadsheetReader` y seed idempotente; verificar que la API arranca contra una base vacía y siembra los datos

## 4. Casos de uso (Application)

- [ ] 4.1 `Result`, `Error`, `PagedResult`, puertos y registro en DI; verificar compilación
- [ ] 4.2 Autenticación: login, logout, perfil, recuperación y restablecimiento, bloqueo, log `Security`; verificar con pruebas del bloqueo al tercer intento
- [ ] 4.3 Usuarios: CRUD, aprobación, estados, pendientes, carga masiva con validadores FluentValidation; verificar con pruebas de permisos por rol
- [ ] 4.4 Menú, roles y catálogos; verificar el menú por rol con una prueba
- [ ] 4.5 Clientes: CRUD, búsqueda por identificación, estado y carga masiva; verificar con pruebas de duplicado y de eliminación con contrato vigente
- [ ] 4.6 Cajas, turnos y atenciones; verificar con pruebas de apertura exclusiva y de atención en caja no abierta
- [ ] 4.7 Servicios, formas de pago, contratos y pagos; verificar con pruebas de cambio de servicio y pago de contrato cancelado
- [ ] 4.8 Reportes de bienvenida y dashboard con los stored procedures; verificar las respuestas contra datos de prueba

## 5. API

- [ ] 5.1 `Program.cs`: Serilog (3 archivos más consola), autenticación JWE con validación de sesión, políticas por rol, ProblemDetails, `IExceptionHandler`, OpenAPI + Swagger UI con Bearer y CORS para desarrollo; verificar que `/swagger` carga
- [ ] 5.2 Endpoints por módulo según el contrato de `design.md`; verificar con `curl` el login y un CRUD completo
- [ ] 5.3 `Backend/README.md` con arquitectura, ejecución, variables y credenciales de demostración; verificar que los comandos documentados funcionan

## 6. Frontend

- [ ] 6.1 Core: sesión con signals, guards (`authGuard`, `guestGuard`, `roleGuard`), interceptores (api, loading, error), notificaciones y barra de carga; verificar con pruebas de guards e interceptor
- [ ] 6.2 Layout: shell con sidebar desde `/api/menu` y topbar; verificar que el menú cambia según el rol
- [ ] 6.3 Módulo auth: login validado, olvido y restablecimiento de contraseña; verificar que el formulario inválido no llama a la API
- [ ] 6.4 Módulos welcome y dashboard (con filtro de fechas); verificar la vista con cada rol
- [ ] 6.5 Módulo users: listado, alta y edición, estado, aprobación y carga masiva; verificar el flujo de administrador y gestor
- [ ] 6.6 Módulos cashes y turns del gestor: asignación de cajeros y turnos; verificar el error al asignar un tercer cajero
- [ ] 6.7 Módulos cashier y clients del cajero: abrir caja, cola, atención, contrato, pagos y cambios; mantenimiento y carga masiva de clientes; verificar un flujo de atención completo
- [ ] 6.8 `Frontend/README.md`; verificar que `ng build` y `ng test` pasan

## 7. Entrega

- [ ] 7.1 Dockerfiles de Backend y Frontend, `docker-compose.yml`, `.env.example`, nginx con proxy; verificar `docker compose up -d --build` y el login desde el navegador
- [ ] 7.2 Colección y entorno de Postman con el CRUD de cada tabla, registro de usuarios y login; verificar ejecutándola con Newman contra Docker
- [ ] 7.3 Carpeta `AI/` con skills y prompts usados, y `README.md` raíz; verificar que los enlaces apuntan a archivos existentes
- [ ] 7.4 Verificación integral: flujo completo admin → gestor → cajero contra Docker y logs de auditoría y seguridad generados

## Workflow follow-up

- Archivar el cambio con `openspec archive isp-cash-management` una vez revisado.
