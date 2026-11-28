# Uso de IA en el desarrollo

La prueba se desarrolló con **Claude Code** (modelo Claude Opus 5.5) como agente de desarrollo, guiado por **OpenSpec** (desarrollo dirigido por especificaciones) y por *skills* (paquetes de instrucciones) oficiales de .NET y Angular.

## Contenido de esta carpeta

| Carpeta | Qué contiene |
|---|---|
| [`prompts/`](prompts/) | El prompt inicial y el encargo que se le dio al subagente del frontend, con lo que reportó y cómo se resolvió. |
| [`skills/`](skills/) | Copia de las skills usadas (también instaladas en `.agents/skills/` y enlazadas en `.claude/skills/` para que el agente las cargue). |

## Skills usadas

| Skill | Origen | Para qué se usó |
|---|---|---|
| `openspec`, `openspec-propose`, `openspec-apply-change`, `openspec-explore`, `openspec-update-change`, `openspec-sync-specs`, `openspec-archive-change` | [Fission-AI/OpenSpec](https://github.com/Fission-AI/OpenSpec) 2.2 (`openspec init --tools claude`), MIT | Propuesta, specs con escenarios, diseño y tareas antes de implementar; aplicación y verificación de las tareas. |
| `dotnet-webapi` | [dotnet/skills](https://github.com/dotnet/skills) (equipo de .NET), MIT | Minimal APIs, `TypedResults`, OpenAPI integrado de .NET 10, ProblemDetails y manejo global de errores. |
| `csharp-expert` | dotnet/skills, MIT | Criterios de C# moderno (records, primary constructors, nullable). |
| `optimizing-ef-core-queries` | dotnet/skills, MIT | Proyecciones de solo lectura, `AsNoTracking`, paginación y filtros globales. |
| `angular-developer`, `angular-new-app` | [angular/skills](https://github.com/angular/skills) (equipo de Angular), MIT | Creación del proyecto, signals, rutas con `loadChildren`, guards funcionales, interceptores, formularios y pruebas con Vitest. |
| `angular-cli-generated-CLAUDE.md` | Generado por `ng new --ai-config=claude-code` | Buenas prácticas de Angular 22 que la CLI deja para los agentes. |

Las skills de terceros se revisaron antes de instalarlas (licencia, contenido y que no ejecutaran comandos remotos). Se descartaron las de `analogjs/angular-skills` porque están marcadas como obsoletas en favor de las oficiales.

## Flujo de trabajo

1. **Lectura del enunciado** (PDF) y preparación del entorno: .NET SDK 10 LTS, Angular CLI 22, OpenSpec 2.2 y SQL Server 2022 en Docker.
2. **Planificación con OpenSpec** (`openspec/changes/isp-cash-management/`):
   - `proposal.md`: por qué y qué cambia.
   - `specs/`: 11 capacidades con requisitos `SHALL/MUST` y escenarios `WHEN/THEN` (identidad, clientes, cajas, turnos, contratos, reportes, auditoría y portal).
   - `design.md`: 14 decisiones técnicas con alternativas, riesgos y el **contrato completo de la API**.
   - `tasks.md`: tareas con su forma de verificación.
   - `openspec validate` confirmó que la propuesta es válida.
3. **Implementación en paralelo**:
   - Agente principal: backend DDD (dominio → aplicación → infraestructura → API) con pruebas en cada capa.
   - Subagente: frontend Angular contra el contrato de `design.md`, sin tocar el backend ni git.
4. **Verificación** (cada tarea de `tasks.md` dice cómo se verifica):
   - 85 pruebas de backend (xUnit) y 58 de frontend (Vitest).
   - Prueba de humo con `curl` de todos los flujos de negocio.
   - Colección de Postman ejecutada con Newman contra Docker a través del proxy de nginx: 91 peticiones, 106 aserciones.
   - Navegación real del portal en un navegador (capturas en [`../docs/screenshots/`](../docs/screenshots/)).
5. **Revisión humana**: el desarrollador revisa el plan y los cambios y es responsable de la entrega.

## Criterios que se le dieron al agente

- Las reglas de negocio viven en el dominio (entidades y value objects), no en endpoints ni en SQL.
- Cada validación del enunciado tiene una sola fuente: el value object del dominio, que FluentValidation reutiliza.
- Nada de secretos reales en el repositorio: las llaves de `appsettings.Development.json`, `docker-compose.yml` y `.env.example` son solo de desarrollo.
- Antes de dar algo por terminado, se ejecuta: compilación con warnings como errores, pruebas, Docker y Newman.
