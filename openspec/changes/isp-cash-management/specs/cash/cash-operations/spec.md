# Spec Delta

## Purpose

Gestionar las cajas físicas de atención, los cajeros asignados a cada una y el uso exclusivo de una caja por un solo cajero a la vez.

## ADDED Requirements

### Requirement: Mantenimiento de cajas
Administradores y gestores SHALL crear, listar, consultar, actualizar (descripción y estado activo) y eliminar de forma lógica las cajas. Una caja abierta por un cajero MUST NOT eliminarse ni desactivarse.

#### Scenario: Desactivar caja en uso
- **WHEN** un gestor intenta desactivar una caja que un cajero tiene abierta
- **THEN** el sistema responde 409

### Requirement: Asignación de cajeros a cajas
Un gestor SHALL asignar y quitar cajeros de una caja. Una caja MUST tener como máximo 2 cajeros asignados, y solo usuarios activos con rol cajero MAY asignarse.

#### Scenario: Tercer cajero
- **WHEN** un gestor intenta asignar un tercer cajero a una caja que ya tiene 2
- **THEN** el sistema responde 409 indicando que la caja admite máximo 2 cajeros

#### Scenario: Asignar un gestor
- **WHEN** un gestor intenta asignar a un usuario con rol gestor
- **THEN** el sistema responde 400

### Requirement: Uso exclusivo de la caja
Para operar una caja, un cajero asignado MUST abrirla. Mientras un cajero la tenga abierta, el otro cajero asignado MUST NOT abrirla ni operar sus turnos. La caja se libera cuando el cajero la cierra o cierra su sesión. Un cajero MUST tener como máximo una caja abierta.

#### Scenario: Segundo cajero intenta abrir
- **WHEN** el cajero B intenta abrir una caja que el cajero A tiene abierta
- **THEN** el sistema responde 409 indicando quién tiene la caja abierta

#### Scenario: Liberación al cerrar sesión
- **WHEN** el cajero A cierra sesión con la caja abierta
- **THEN** la caja queda libre y el cajero B puede abrirla

#### Scenario: Cajero no asignado
- **WHEN** un cajero intenta abrir una caja a la que no está asignado
- **THEN** el sistema responde 403
