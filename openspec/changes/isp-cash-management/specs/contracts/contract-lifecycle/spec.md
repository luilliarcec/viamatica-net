# Spec Delta

## Purpose

Gestionar el ciclo de vida de los contratos de servicio de internet de cada cliente (contratación, cambio de servicio, cambio de forma de pago, cancelación) y los pagos asociados.

## ADDED Requirements

### Requirement: Contratación de servicio
Un cajero SHALL registrar un contrato para un cliente activo indicando el servicio y la forma de pago. El contrato MUST quedar en estado vigente (`VIG`), con fecha de inicio actual y fecha de fin a 12 meses. Un cliente MUST tener como máximo un contrato vigente por servicio.

#### Scenario: Nuevo contrato
- **WHEN** un cajero contrata el servicio "Fibra 100" para un cliente activo con pago en efectivo
- **THEN** se crea un contrato `VIG` con inicio hoy y fin dentro de 12 meses

#### Scenario: Cliente inactivo
- **WHEN** se intenta contratar un servicio para un cliente inactivo
- **THEN** el sistema responde 409

### Requirement: Cambio de servicio
Cuando un cliente cambia su servicio por otro de mayor o menor velocidad, el contrato actual MUST pasar a sustituido (`SUS`) y el sistema MUST crear un nuevo contrato con estado de renovación de servicio (`REN`), el nuevo servicio, la misma forma de pago y la misma fecha de fin del contrato original. El nuevo servicio MUST ser distinto del actual.

#### Scenario: Subir de velocidad
- **WHEN** un cliente con contrato vigente de "Fibra 100" (fin 2027-06-30) cambia a "Fibra 300"
- **THEN** el contrato original queda `SUS` y existe un contrato `REN` de "Fibra 300" con fin 2027-06-30

#### Scenario: Mismo servicio
- **WHEN** se pide cambiar al mismo servicio contratado
- **THEN** el sistema responde 400

### Requirement: Cambio de forma de pago
El sistema SHALL cambiar la forma de pago de un contrato activo (`VIG` o `REN`) sin alterar sus fechas ni su estado.

#### Scenario: Cambio a tarjeta
- **WHEN** un cajero cambia la forma de pago de un contrato vigente a tarjeta de crédito
- **THEN** el contrato conserva estado y fechas y su forma de pago es tarjeta de crédito

### Requirement: Cancelación de contrato
Cuando un cliente cancela su contrato, el sistema MUST cambiar el estado a cancelado (`CAN`) y la fecha de fin a la fecha de cancelación. Un contrato sustituido o cancelado MUST NOT modificarse.

#### Scenario: Cancelación
- **WHEN** un cajero cancela un contrato vigente
- **THEN** el contrato queda `CAN` con fecha de fin igual a la fecha de cancelación

#### Scenario: Cancelar un contrato ya cancelado
- **WHEN** se intenta cancelar un contrato `CAN`
- **THEN** el sistema responde 409

### Requirement: Consulta y baja lógica de contratos
Los cajeros SHALL listar contratos (por cliente y estado) y consultar su detalle con cliente, servicio, forma de pago y estado. La eliminación de contratos MUST ser lógica y solo un administrador MAY realizarla.

#### Scenario: Contratos de un cliente
- **WHEN** un cajero consulta los contratos de un cliente
- **THEN** recibe todos sus contratos con su estado, incluidos los sustituidos y cancelados

### Requirement: Pagos
Un cajero SHALL registrar pagos de un contrato activo, con monto mayor que 0, la forma de pago y la fecha del pago. Los pagos SHALL listarse por cliente o contrato. La eliminación de un pago MUST ser lógica y solo un administrador MAY realizarla.

#### Scenario: Pago de contrato cancelado
- **WHEN** se intenta registrar un pago de un contrato cancelado
- **THEN** el sistema responde 409
