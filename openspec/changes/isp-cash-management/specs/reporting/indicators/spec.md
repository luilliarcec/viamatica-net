# Spec Delta

## Purpose

Dar a cada rol la información que necesita al entrar (resumen de bienvenida) y al administrador una vista de indicadores de usuarios, cajas, cajeros y gestores filtrable por fechas.

## ADDED Requirements

### Requirement: Resumen de bienvenida por rol
El sistema SHALL devolver al usuario autenticado sus datos y el total de turnos atendidos en el día actual según su rol: para un cajero, los que él atendió; para un gestor, los turnos que él asignó y que fueron atendidos por los cajeros; para un administrador, el total de todos los turnos atendidos. Para un gestor, el resumen MUST incluir además la lista de usuarios que creó y siguen pendientes de aprobación.

#### Scenario: Bienvenida del gestor
- **WHEN** un gestor que asignó 5 turnos hoy, de los cuales 3 fueron atendidos, consulta su bienvenida
- **THEN** recibe sus datos, el total 3 y sus usuarios pendientes de aprobación

#### Scenario: Bienvenida del administrador
- **WHEN** un administrador consulta su bienvenida
- **THEN** recibe el total de turnos atendidos hoy en todas las cajas

### Requirement: Indicadores del dashboard de administrador
Solo un administrador SHALL consultar los indicadores del dashboard, filtrados por un rango de fechas (por defecto, el día actual): usuarios por estado (activos, inactivos, bloqueados, pendientes), usuarios con sesión activa e inactiva, y por caja, por cajero y por gestor los turnos creados, atendidos y cancelados en el rango.

#### Scenario: Filtro por rango de fechas
- **WHEN** un administrador consulta los indicadores del 1 al 7 de noviembre
- **THEN** los totales de turnos consideran solo los turnos de ese rango

#### Scenario: Acceso de un gestor
- **WHEN** un gestor intenta consultar los indicadores del dashboard
- **THEN** el sistema responde 403

#### Scenario: Rango inválido
- **WHEN** la fecha inicial es posterior a la final
- **THEN** el sistema responde 400
