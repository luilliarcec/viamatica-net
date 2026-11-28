# Prompt del subagente del frontend (Claude Code → subagente "fork")

El agente principal construyó el backend y delegó el frontend a un subagente que heredó todo el contexto de la conversación (enunciado, specs y diseño). Este es el encargo que recibió:

---

Eres el fork encargado del FRONTEND. Implementa por completo las tareas 1.3 y 6.1–6.8 de `openspec/changes/isp-cash-management/tasks.md`, más `Frontend/Dockerfile` y `Frontend/nginx.conf`, siguiendo `design.md` (D13, D14 y la sección "API contract", que es el contrato exacto del backend) y la spec `specs/web/portal-shell/spec.md` (más las specs de cada módulo para las reglas de validación de los formularios).

Alcance y reglas:
- Trabaja SOLO dentro de `Frontend/`. No toques `Backend/`, `openspec/`, `.agents/`, `.claude/` de la raíz ni archivos de la raíz. No ejecutes ningún comando git. No marques checkboxes en tasks.md; repórtame qué quedó hecho.
- Antes de escribir código lee la skill `.agents/skills/angular-developer/SKILL.md` y las referencias que apliquen (components, signals-overview, http-client, route-guards, loading-strategies, reactive-forms, naming-conventions, testing-fundamentals). Síguelas.
- Crea el proyecto con `ng new` (`--routing --style=scss --ssr=false --skip-git --ai-config`). Angular 22 standalone + zoneless + signals; formularios reactivos con validadores propios que replican las reglas de la API (usuario 8–20 alfanumérico con letra y número; contraseña 8–30 con mayúscula y número; identificación 10–13 dígitos; teléfono 10 dígitos que empiece con 09; dirección y referencia 20–100).
- Modularidad OBLIGATORIA: cada feature (`auth`, `welcome`, `dashboard`, `users`, `cashes`, `turns`, `cashier`, `clients`) en `src/app/features/<feature>/` con su `<feature>.routes.ts`. `app.routes.ts` SOLO referencia features con `loadChildren`. Las rutas privadas cuelgan del shell con `canMatch: [authGuard]`, y cada feature tiene `canMatch: [roleGuard]` + `data: { roles: [...] }`. `guestGuard` en /auth.
- El menú del sidebar se construye SOLO con `GET /api/menu` (nada fijo en el código).
- Interceptores funcionales: api (Authorization Bearer, `X-Request-Id`, `Accept-Language: es`), loading (contador en signal → barra de progreso global) y error (401 → limpia la sesión y va a /auth/login; ProblemDetails → mensaje con `detail` y `errors` por campo). Mensajes de éxito en cada operación. El token va en sessionStorage; el frontend NO decodifica el token (es JWE).
- Pantallas: login, forgot-password, reset-password; welcome para todos los roles; dashboard ADMIN con filtro de fechas; users (ADMIN completo con aprobación y carga masiva; GESTOR crea usuarios pendientes y ve los suyos); cashes (asignar/quitar cajeros, error 409 del tercer cajero); turns (GESTOR); cashier (abrir/cerrar caja, cola, atención, contratar, pagar, cambiar servicio, cambiar forma de pago, cancelar); clients (CAJERO, con carga masiva).
- Desarrollo local con `proxy.conf.mjs` (variable `API_URL`) y el puerto del usuario (`devport 4200` → 14200).
- Docker: build multi-stage (node → nginx) y nginx con proxy de `/api/` hacia `http://api:8080`.
- Pruebas con Vitest de guards, interceptor y validadores; `ng build` y `ng test` DEBEN pasar.
- `Frontend/README.md` en español.
- Clean code: componentes pequeños, servicios de API por feature, modelos tipados iguales a los DTO, sin `any`, control flow `@if/@for`, `inject()`.

Al terminar, responde con las tareas completadas, resultados de build y pruebas, desviaciones o supuestos sobre el contrato de la API y los comandos/skills usados.

---

## Lo que reportó y cómo se resolvió

| Reporte del subagente | Resolución |
|---|---|
| PrimeNG 22 ahora tiene licencia comercial y muestra un aviso sin llave; se usó **Angular Material 3** (MIT). | Se actualizó la decisión D13 del diseño. |
| El ícono del menú se interpreta como nombre de Material Symbols. | El seed del menú usa nombres de Material Symbols (`home`, `monitoring`, …). |
| La carga masiva sugiere encabezados en inglés. | El backend acepta encabezados en español o inglés. |
| `GET /attentions/current` debe responder 204 sin atención en curso. | Implementado así. |
| 58 pruebas de Vitest en verde y build de producción correcto. | Verificado luego con el portal real contra la API en Docker. |
