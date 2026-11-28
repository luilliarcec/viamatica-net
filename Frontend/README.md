# Frontend: portal de gestión de caja (Angular 22)

Portal web de la prueba técnica de Viamatica para un proveedor de servicios de internet. Lo usan administradores, gestores y cajeros. Consume la API REST de `../Backend` según el contrato de `openspec/changes/isp-cash-management/design.md` (sección *API contract*).

## Stack

| Tema | Elección |
|---|---|
| Framework | Angular 22.3: componentes standalone, **zoneless**, signals, `OnPush` (por defecto en v22) |
| Plantilla de diseño | **Angular Material 3** (tema azure/blue) con íconos **Material Symbols** autoalojados |
| Formularios | Reactive Forms tipados, con validadores propios que replican las reglas de la API |
| Datos | `HttpClient` con interceptores funcionales y `rxResource` para lecturas reactivas |
| Gráficos | Chart.js (solo en el módulo de dashboard, cargado de forma diferida) |
| Pruebas | Vitest (runner por defecto de Angular 22) con `TestBed` y `HttpTestingController` |
| Servidor | nginx (imagen Docker), que también hace de proxy de `/api` hacia la API |

## Estructura modular

```
src/app/
├── app.routes.ts        # Rutas raíz: solo referencian módulos con loadChildren
├── app.config.ts        # Router, HttpClient + interceptores, locale es-EC, Material
├── core/                # Singletons transversales
│   ├── auth/            # SessionStore (signals + sessionStorage), AuthApi, guards
│   ├── http/            # Interceptores api / loading / error, ProblemDetails
│   ├── menu/            # MenuApi (GET /api/menu) y pipe de íconos
│   ├── models/          # Tipos del contrato de la API (DTOs)
│   └── ui/              # LoadingStore (barra de carga) y Notifier (mensajes)
├── layout/shell/        # Sidebar con el menú de la BD + barra superior + <router-outlet>
├── shared/              # Reutilizable entre módulos
│   ├── components/      # Encabezado, chips de estado, confirmación, carga masiva, formulario de cliente
│   ├── data-access/     # APIs usadas por más de un módulo (clientes, cajas, catálogos)
│   └── validators/      # Reglas de usuario, contraseña, identificación, teléfono, longitudes
└── features/            # Un módulo por funcionalidad, cada uno con su <feature>.routes.ts
    ├── auth/            # login · forgot-password · reset-password
    ├── welcome/         # bienvenida
    ├── dashboard/       # indicadores (Chart.js)
    ├── users/           # administración de usuarios
    ├── cashes/          # cajas y asignación de cajeros
    ├── turns/           # asignación de turnos
    ├── cashier/         # procesos de caja (cola, atención, contratos, pagos)
    └── clients/         # mantenimiento de clientes
```

### Módulos, rutas y roles

| Módulo | Ruta | Roles | Qué hace |
|---|---|---|---|
| `auth` | `/auth/login`, `/auth/forgot-password`, `/auth/reset-password?token=` | Público (`guestGuard`) | Inicio de sesión validado, recuperación y restablecimiento de contraseña |
| `welcome` | `/welcome` | Todos | Datos del usuario, turnos atendidos hoy según el rol y, para el gestor, sus usuarios pendientes de aprobación |
| `dashboard` | `/dashboard` | ADMIN | Usuarios por estado y sesión; turnos por caja, cajero y gestor con filtro de fechas |
| `users` | `/users` | ADMIN, GESTOR | ADMIN: listado con filtros, alta, edición, estados, aprobación o rechazo, baja y carga masiva. GESTOR: alta (queda pendiente) y consulta de los usuarios que creó |
| `cashes` | `/cashes` | ADMIN, GESTOR | CRUD de cajas y asignación de hasta 2 cajeros (el 409 del tercero se muestra como mensaje) |
| `turns` | `/turns` | GESTOR | Alta de turnos por caja y tipo de atención (código `AC0001`…), filtros, reasignación y baja de pendientes |
| `cashier` | `/cashier` | CAJERO | Abrir o cerrar su caja, cola de turnos, buscar o registrar al cliente por identificación, contratar, pagar, cambiar servicio o forma de pago, cancelar contrato y finalizar la atención |
| `clients` | `/clients` | CAJERO | Listado con búsqueda, alta, edición (la identificación no cambia), estado, baja y carga masiva |

El menú lateral **no está escrito en el código**: el shell lo construye con `GET /api/menu`, que devuelve las opciones guardadas en la base de datos para el rol del usuario. El campo `icon` puede ser un nombre de Material Symbols (`point_of_sale`) o la nomenclatura de PrimeIcons (`pi pi-users`), que se traduce automáticamente.

## Seguridad y comunicación con la API

- **Rutas protegidas**: la zona privada cuelga del shell con `canMatch: [authGuard]`, y cada módulo tiene `canMatch: [roleGuard]` con `data.roles`. Si el rol no coincide, el módulo ni se descarga y el usuario vuelve a `/welcome`; sin sesión, va a `/auth/login`.
- **Interceptores** (en este orden):
  1. `apiInterceptor`: solo para peticiones a la API, agrega `Authorization: Bearer <token>`, `X-Request-Id` (UUID por petición, para correlacionar con Serilog), `Accept-Language: es` y `Accept: application/json`. El token no se envía a otros orígenes.
  2. `loadingInterceptor`: lleva un contador de peticiones en curso que muestra la barra de progreso global.
  3. `errorInterceptor`: ante un 401 limpia la sesión local y lleva al login con un aviso. En el resto muestra el `ProblemDetails` de la API (detalle y errores por campo). Con `HttpContextToken` cada petición puede desactivar el mensaje global (p. ej. el 404 esperado al buscar un cliente no registrado).
- **El token no se decodifica en el cliente**: la API emite un JWE (JWT con claims cifrados), ilegible sin la llave del servidor. Los datos del usuario salen de la respuesta del login y de `GET /api/auth/me`. El token y su expiración se guardan en `sessionStorage`, que se borra al cerrar la pestaña.
- Los formularios validan en el cliente con las mismas reglas que la API antes de enviar. La API vuelve a validar todo.

## Ejecución local

Requisitos: Node 22.22+, 24.15+ o 26, y npm 11.

```bash
npm ci
API_URL=http://localhost:8080 npm start -- --port 4200   # proxy de /api → API_URL
```

`proxy.conf.mjs` reenvía `/api` al backend definido en `API_URL` (por defecto `http://localhost:8080`). En un equipo compartido usa tus propios puertos, por ejemplo `API_URL=http://localhost:18080 npm start -- --port 14200`.

Credenciales de demostración (las siembra el backend): `admin001 / Admin1234`, `gestor01 / Gestor123`, `cajero01 / Cajero123`.

## Pruebas y compilación

```bash
npx ng test --watch=false   # Vitest: guards, interceptores, validadores, sesión, login y shell
npx ng build                # compilación de producción en dist/viamatica-portal/browser
```

Las pruebas cubren `authGuard`, `guestGuard` y `roleGuard`; los interceptores `apiInterceptor` y `errorInterceptor`; los validadores de usuario, contraseña, identificación, teléfono, longitudes, confirmación y rango de fechas; `SessionStore`; el login (un formulario inválido no llama a la API) y el shell (el menú se arma con lo que devuelve `/api/menu`).

## Docker

`Dockerfile` multi-stage: `node:24-alpine` compila y `nginx:1.29-alpine` sirve. `nginx.conf`:

- sirve la SPA con `try_files … /index.html`, de modo que funcionan los enlaces profundos como `/auth/reset-password?token=…`;
- hace proxy de `/api/` a `http://api:8080` (el servicio de `docker-compose.yml`), así el navegador habla con un solo origen y no hace falta CORS;
- resuelve `api` en cada petición con el DNS de Docker, así nginx arranca aunque la API todavía no esté lista;
- `client_max_body_size 5m` para las cargas masivas, `gzip`, cabeceras de seguridad y `GET /healthz` para el healthcheck.

```bash
docker build -t viamatica-portal .
```

Se levanta junto al resto del sistema con el `docker-compose.yml` de la raíz.

## Decisiones

- **Standalone + `loadChildren` = "rutas que llaman a módulos".** En Angular 22, los NgModules son legado y la guía oficial recomienda componentes standalone. Cada carpeta de `features/` es un módulo funcional con su propio `*.routes.ts`, y `app.routes.ts` solo los referencia con `loadChildren: () => import('./features/x/x.routes')`. El enrutador carga cada módulo de forma diferida, en su propio chunk (se ve en la salida de `ng build`), y `canMatch` impide descargarlo si el usuario no tiene el rol.
- **Angular Material en lugar de PrimeNG.** Desde la versión 22, PrimeNG exige una clave de licencia comercial: sin ella, muestra un aviso dentro de la aplicación. Angular Material es MIT, lo mantiene el equipo de Angular y sale a la par de cada versión del framework.
- **Reactive Forms en lugar de Signal Forms.** Signal Forms ya es estable en v22, pero los controles de Angular Material se integran con Reactive Forms sin capas extra, y los validadores propios se prueban como funciones puras.
- **Servicios de datos por módulo.** Cada módulo tiene su `*-api.ts`; los recursos que usan varios módulos (clientes, cajas, catálogos) están en `shared/data-access` para que un módulo no importe de otro.
- **Estados del turno fijos en el cliente.** La API no expone un catálogo para ellos (`PEN`, `ENA`, `ATE`, `CAN`, según el diseño D8), así que el filtro de turnos los define en `turn.model.ts`.
