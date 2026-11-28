# Spec Delta

## Purpose

Asignar turnos a las cajas, identificarlos con un código según el tipo de atención y registrar cómo los atiende cada cajero.

## ADDED Requirements

### Requirement: Creación de turnos por caja
Un gestor SHALL crear turnos para una caja activa indicando el tipo de atención. El turno MUST registrar la fecha y hora de creación, la caja y el gestor que lo asignó.

#### Scenario: Turno creado
- **WHEN** un gestor crea un turno de tipo "Atención al cliente" para la caja 1
- **THEN** el turno queda pendiente, asociado a la caja 1 y al gestor

#### Scenario: Caja inactiva
- **WHEN** un gestor crea un turno para una caja inactiva
- **THEN** el sistema responde 409

### Requirement: Código del turno
La descripción del turno MUST tener exactamente 6 caracteres: 2 letras mayúsculas que identifican el tipo de atención seguidas de 4 dígitos secuenciales por tipo y por día (por ejemplo `AC0001` para Atención al cliente y `PS0001` para Pago de servicio). La secuencia MUST reiniciarse cada día y MUST NOT repetirse aun con creaciones simultáneas.

#### Scenario: Secuencia por tipo
- **WHEN** en el mismo día ya existen `AC0001`, `AC0002` y `PS0001`, y se crea un turno de Atención al cliente
- **THEN** su código es `AC0003`

#### Scenario: Nuevo día
- **WHEN** se crea el primer turno de Pago de servicio de un día nuevo
- **THEN** su código es `PS0001`

### Requirement: Mantenimiento de turnos
Gestores SHALL listar (por caja, fecha y estado), consultar, reasignar a otra caja y eliminar de forma lógica turnos pendientes. Un turno en atención o atendido MUST NOT modificarse ni eliminarse. Un cajero SHALL listar los turnos pendientes de la caja que tiene abierta.

#### Scenario: Eliminar turno atendido
- **WHEN** un gestor intenta eliminar un turno ya atendido
- **THEN** el sistema responde 409

### Requirement: Atención de turnos
Un cajero con la caja abierta SHALL iniciar la atención de un turno pendiente de esa caja indicando el cliente atendido, y SHALL finalizarla como atendida o cancelada. La atención MUST registrar el cajero, el cliente, el tipo de atención, el estado y las horas de inicio y fin. Un cajero MUST tener como máximo una atención en curso.

#### Scenario: Atender turno de otra caja
- **WHEN** un cajero intenta atender un turno de una caja que no tiene abierta
- **THEN** el sistema responde 403

#### Scenario: Finalizar atención
- **WHEN** el cajero finaliza la atención como atendida
- **THEN** el turno pasa a atendido y cuenta en los indicadores del día
