# Spec Delta

## Purpose

Guardar el menú de navegación en la base de datos y entregarlo filtrado por el rol del usuario autenticado, para que el frontend no tenga las opciones de menú fijas en el código.

## ADDED Requirements

### Requirement: Menú por rol desde la base de datos
El sistema SHALL almacenar las opciones de menú (título, ícono, ruta y orden) y su asignación a roles en la base de datos, y SHALL devolver al usuario autenticado solo las opciones activas de su rol, ordenadas.

#### Scenario: Menú del cajero
- **WHEN** un cajero autenticado solicita su menú
- **THEN** recibe solo las opciones de cajero (inicio, procesos de caja y clientes) y ninguna de administración

#### Scenario: Opción desactivada
- **WHEN** una opción de menú se marca como inactiva en la base de datos
- **THEN** deja de devolverse sin desplegar una nueva versión del frontend

### Requirement: Catálogo de roles
El sistema SHALL tener los roles administrador, gestor y cajero, y SHALL exponer su listado a los usuarios autenticados.

#### Scenario: Listado de roles
- **WHEN** un usuario autenticado consulta los roles
- **THEN** recibe los tres roles con su código y nombre
