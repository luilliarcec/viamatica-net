# Spec Delta

## Purpose

Mantener el catálogo de servicios de internet que se pueden contratar, con sus equipos, velocidad y precio, y el catálogo de formas de pago.

## ADDED Requirements

### Requirement: Mantenimiento de servicios
Un administrador SHALL crear, actualizar y eliminar de forma lógica servicios de internet con nombre (único, hasta 100 caracteres), descripción (hasta 150 caracteres), velocidad en Mbps (entero mayor que 0), precio (decimal mayor que 0 con 2 decimales) y la lista de equipos incluidos. Cualquier usuario autenticado SHALL listar y consultar los servicios activos. Un servicio con contratos vigentes MUST NOT eliminarse.

#### Scenario: Precio inválido
- **WHEN** se crea un servicio con precio 0
- **THEN** el sistema responde 400

#### Scenario: Servicio con equipos
- **WHEN** se consulta un servicio
- **THEN** la respuesta incluye su velocidad, precio y los nombres de sus equipos

### Requirement: Formas de pago
El sistema SHALL tener un catálogo de formas de pago (por ejemplo efectivo, tarjeta de crédito, débito bancario y transferencia) que un administrador SHALL mantener y que cualquier usuario autenticado SHALL listar.

#### Scenario: Listado de formas de pago
- **WHEN** un cajero consulta las formas de pago
- **THEN** recibe las formas de pago activas
