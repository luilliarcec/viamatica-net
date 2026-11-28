# Spec Delta

## Purpose

Dejar un registro estructurado y consultable de lo que ocurre en el sistema: cambios de datos, errores, alertas y accesos, para auditoría y soporte.

## ADDED Requirements

### Requirement: Auditoría de altas, cambios y bajas
Cada creación, actualización y eliminación (incluidas las lógicas) de una entidad del dominio MUST registrarse en el log de auditoría con: tipo de operación, entidad, identificador, usuario que la hizo, fecha y hora, y los campos modificados con su valor anterior y nuevo. Los datos sensibles (contraseñas, tokens, correo e identificación cifrados) MUST NOT aparecer en claro en el log.

#### Scenario: Actualización de un cliente
- **WHEN** un cajero cambia el teléfono de un cliente
- **THEN** el log de auditoría tiene una entrada `Updated` de la entidad cliente con el usuario, el campo teléfono y sus valores anterior y nuevo

#### Scenario: Alta de usuario
- **WHEN** se crea un usuario
- **THEN** el log de auditoría registra la operación sin mostrar el hash de la contraseña

### Requirement: Registro de errores y alertas
Toda excepción no controlada MUST registrarse como error con el identificador de la petición y la ruta, y la API MUST responder un error 500 genérico sin detalles internos. Las situaciones anómalas controladas (accesos denegados, conflictos de concurrencia, bloqueos de usuario) MUST registrarse como alerta.

#### Scenario: Error no controlado
- **WHEN** ocurre una excepción no controlada en un endpoint
- **THEN** se registra un error con su traza y el cliente recibe un ProblemDetails 500 con el id de la petición

### Requirement: Registro de inicios de sesión
Cada inicio de sesión exitoso, fallido o bloqueado, cada cierre de sesión y cada solicitud de recuperación de contraseña MUST registrarse en el log de seguridad con el usuario, el resultado, la IP y la fecha.

#### Scenario: Inicio de sesión fallido
- **WHEN** un usuario falla su contraseña
- **THEN** el log de seguridad registra el intento fallido con el usuario, la IP y el número de intentos

### Requirement: Destinos del log
Los logs MUST escribirse en consola y en archivos diarios separados para la aplicación, la auditoría y la seguridad, en un volumen persistente cuando se ejecuta con Docker.

#### Scenario: Archivos diarios
- **WHEN** la API corre durante un día con actividad
- **THEN** existen los archivos de log del día para aplicación, auditoría y seguridad
