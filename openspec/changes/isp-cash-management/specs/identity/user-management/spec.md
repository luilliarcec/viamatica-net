# Spec Delta

## Purpose

Administrar los usuarios internos del sistema (administradores, gestores y cajeros): quién puede crearlos, cómo se aprueban, qué datos se validan y cómo se protegen los datos sensibles.

## ADDED Requirements

### Requirement: Permisos de creación de usuarios
Un administrador SHALL poder crear gestores y cajeros, que quedan activos de inmediato. Un gestor SHALL poder crear gestores y cajeros, que quedan pendientes de aprobación. Ningún otro rol MAY crear usuarios, y nadie MAY crear administradores desde la API.

#### Scenario: Alta por administrador
- **WHEN** un administrador crea un cajero con datos válidos
- **THEN** el usuario queda en estado activo, con el administrador como aprobador y fecha de aprobación

#### Scenario: Alta por gestor
- **WHEN** un gestor crea un cajero con datos válidos
- **THEN** el usuario queda en estado pendiente de aprobación y no puede iniciar sesión

#### Scenario: Cajero intenta crear un usuario
- **WHEN** un cajero intenta crear un usuario
- **THEN** el sistema responde 403

### Requirement: Aprobación de usuarios
Solo un administrador SHALL aprobar o rechazar usuarios pendientes. Aprobar MUST dejar al usuario activo y registrar quién y cuándo aprobó. Rechazar MUST eliminarlo de forma lógica.

#### Scenario: Aprobación
- **WHEN** un administrador aprueba un usuario pendiente
- **THEN** el usuario pasa a activo con aprobador y fecha de aprobación

### Requirement: Reglas del nombre de usuario
El nombre de usuario MUST tener entre 8 y 20 caracteres, solo letras y números, al menos una letra y al menos un número, y MUST ser único (sin distinguir mayúsculas), incluso frente a usuarios eliminados lógicamente.

#### Scenario: Nombre con caracteres especiales
- **WHEN** se intenta crear el usuario `cajero_01`
- **THEN** el sistema responde 400 indicando que solo se permiten letras y números

#### Scenario: Nombre duplicado
- **WHEN** se intenta crear un usuario con un nombre ya registrado
- **THEN** el sistema responde 409

### Requirement: Reglas de la contraseña
La contraseña MUST tener entre 8 y 30 caracteres, al menos un número y al menos una letra mayúscula.

#### Scenario: Contraseña sin mayúscula
- **WHEN** se intenta crear un usuario con la contraseña `clave1234`
- **THEN** el sistema responde 400 indicando que falta una letra mayúscula

### Requirement: Protección de datos sensibles
La contraseña MUST almacenarse con un hash adaptativo con sal (nunca reversible). El correo y la identificación MUST almacenarse cifrados; para buscarlos y garantizar su unicidad el sistema MUST usar un índice determinista (HMAC) en lugar del valor en claro. Las respuestas de la API MUST mostrar el correo y la identificación descifrados y nunca la contraseña.

#### Scenario: Revisión de la base de datos
- **WHEN** se consulta directamente la tabla de usuarios
- **THEN** el correo, la identificación y la contraseña no aparecen en texto plano

#### Scenario: Correo duplicado
- **WHEN** se intenta crear un usuario con un correo ya usado por otro usuario
- **THEN** el sistema responde 409

### Requirement: Mantenimiento de usuarios
Un administrador SHALL listar (con búsqueda, filtro por rol y estado, y paginación), consultar, actualizar (nombres, apellidos, correo, identificación y rol entre gestor y cajero), cambiar el estado (activo, inactivo, bloqueado) y eliminar de forma lógica a gestores y cajeros. Un gestor SHALL listar los usuarios que él creó. Las eliminaciones MUST ser lógicas y los registros eliminados MUST quedar fuera de los listados.

#### Scenario: Eliminación lógica
- **WHEN** un administrador elimina un cajero
- **THEN** el registro queda marcado como eliminado con fecha y autor, deja de aparecer en los listados y no puede iniciar sesión

#### Scenario: Cambio de estado a inactivo
- **WHEN** un administrador inactiva un usuario con sesión abierta
- **THEN** su sesión se cierra y no puede volver a iniciar sesión hasta ser reactivado

### Requirement: Carga masiva de usuarios
Un administrador SHALL cargar gestores y cajeros desde un archivo `.xlsx` o `.csv` con columnas de usuario, correo, identificación, nombres, apellidos, rol y contraseña. Cada fila MUST validarse con las mismas reglas del alta individual; las filas válidas se crean y las inválidas se reportan con número de fila y motivo, sin detener la carga.

#### Scenario: Archivo con filas mixtas
- **WHEN** se carga un archivo con 3 filas válidas y 1 fila con usuario duplicado
- **THEN** se crean 3 usuarios y el resultado reporta la fila inválida con el motivo "usuario duplicado"
