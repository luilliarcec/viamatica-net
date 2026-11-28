# Prompt inicial (usuario → Claude Code)

> En descargas tenemos este archivo PRUEBA ASPIRANTES .NET CORE - ANGULAR 003 Dev IA (4) (2).pdf es de una prueba tecnica con AI, por favor realizala completa usa buenas practicas, clean code y las arquitecturas planteadas DDD, modularizada, si necesitas skills para ellas, instalalas, además usa openspec. Crea el repo privado en mi github.

## Contexto adjunto

- El PDF del enunciado (5 páginas): esquema de base de datos de ejemplo, reglas de negocio, requerimientos del backend (CRUD, validaciones, DDD/Onion, eliminaciones lógicas, Swagger, EF/Dapper, JWT con claims cifrados, stored procedures) y del frontend (login, bienvenida, dashboard, administración de usuarios, turnos, procesos de caja, clientes, menú desde la base de datos, módulos, protección de rutas, interceptor), más los entregables (Docker, Serilog, carpeta de IA, README, scripts SQL, Postman).

## Cómo se interpretó

1. Planificar con **OpenSpec** antes de escribir código: propuesta, 11 capacidades con escenarios, diseño con el contrato de la API y tareas (`openspec/changes/isp-cash-management/`).
2. Instalar skills que guíen la implementación: las oficiales del equipo de .NET y de Angular, más las de OpenSpec (ver `../skills/`).
3. Implementar el backend (DDD por capas) y, en paralelo, delegar el frontend a un subagente con el contrato de la API como única fuente de verdad (ver `02-prompt-subagente-frontend.md`).
4. Verificar todo: pruebas unitarias, prueba de humo con `curl`, colección de Postman con Newman contra Docker y navegación real del portal.
