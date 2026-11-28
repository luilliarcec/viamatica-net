# Spec Delta

## Purpose

Registrar y mantener a los clientes de la empresa (quienes contratan los servicios), garantizando un único registro por identificación y la calidad de sus datos de contacto.

## ADDED Requirements

### Requirement: Registro único por identificación
El sistema SHALL registrar un cliente una sola vez por número de identificación. Antes de registrar, el cajero MUST poder buscar al cliente por identificación. Intentar registrar una identificación existente MUST responder 409, aunque el cliente esté eliminado lógicamente.

#### Scenario: Cliente ya registrado
- **WHEN** un cajero busca la identificación `0912345678`, que ya existe
- **THEN** el sistema devuelve los datos del cliente para atenderlo sin registrarlo de nuevo

#### Scenario: Identificación duplicada
- **WHEN** se intenta registrar un cliente con una identificación existente
- **THEN** el sistema responde 409

### Requirement: Validación de datos del cliente
El sistema MUST validar: nombres y apellidos obligatorios (hasta 50 caracteres); identificación solo numérica de 10 a 13 dígitos; correo con formato válido (hasta 120 caracteres); teléfono solo numérico, de 10 dígitos y que empiece con `09`; dirección y referencia de la dirección de 20 a 100 caracteres.

#### Scenario: Teléfono que no empieza con 09
- **WHEN** se registra un cliente con teléfono `0812345678`
- **THEN** el sistema responde 400 indicando que el teléfono debe empezar con 09

#### Scenario: Identificación con letras
- **WHEN** se registra un cliente con identificación `09123A5678`
- **THEN** el sistema responde 400 indicando que solo se permiten números

#### Scenario: Dirección corta
- **WHEN** se registra un cliente con dirección `Calle 1`
- **THEN** el sistema responde 400 indicando el mínimo de 20 caracteres

### Requirement: Mantenimiento de clientes
Un cajero SHALL listar (con búsqueda y paginación), consultar, actualizar (nombres, apellidos, correo, teléfono, dirección y referencia; la identificación no se modifica), cambiar el estado (activo o inactivo) y eliminar de forma lógica a los clientes. Un cliente con un contrato vigente MUST NOT eliminarse.

#### Scenario: Eliminar cliente con contrato vigente
- **WHEN** un cajero intenta eliminar un cliente con contrato vigente
- **THEN** el sistema responde 409 y el cliente no se elimina

#### Scenario: Cliente inactivo
- **WHEN** un cajero inactiva a un cliente
- **THEN** el cliente sigue visible en los listados pero no puede contratar nuevos servicios

### Requirement: Carga masiva de clientes
Un cajero SHALL cargar clientes desde un archivo `.xlsx` o `.csv` con columnas de nombres, apellidos, identificación, correo, teléfono, dirección y referencia. Cada fila MUST validarse con las mismas reglas del registro individual; las filas válidas se crean y las inválidas se reportan con número de fila y motivo.

#### Scenario: Fila con identificación repetida
- **WHEN** el archivo contiene una identificación ya registrada
- **THEN** esa fila se reporta como inválida y el resto se procesa
