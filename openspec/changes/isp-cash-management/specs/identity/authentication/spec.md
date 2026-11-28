# Spec Delta

## Purpose

Autenticar a los usuarios internos (administradores, gestores y cajeros), emitir un token cuyo contenido no sea legible por terceros y llevar control de sesiones, bloqueos y recuperación de contraseña.

## ADDED Requirements

### Requirement: Inicio de sesión con credenciales
El sistema SHALL autenticar a un usuario con su nombre de usuario y contraseña, y MUST rechazar el acceso cuando el usuario no existe, está eliminado, inactivo, bloqueado o pendiente de aprobación. Los campos MUST validarse (obligatorios y longitudes) antes de consultar la base de datos.

#### Scenario: Credenciales válidas
- **WHEN** un usuario activo envía su nombre de usuario y contraseña correctos
- **THEN** el sistema responde 200 con un token de acceso, su fecha de expiración y los datos básicos del usuario (id, usuario, nombres, correo, rol)

#### Scenario: Contraseña incorrecta
- **WHEN** un usuario envía una contraseña incorrecta
- **THEN** el sistema responde 401 con un mensaje genérico que no revela si el usuario existe

#### Scenario: Usuario pendiente de aprobación
- **WHEN** un usuario creado por un gestor y aún no aprobado intenta iniciar sesión
- **THEN** el sistema responde 403 indicando que la cuenta está pendiente de aprobación

### Requirement: Token con claims cifrados
El token de acceso MUST ser un JWT firmado y además cifrado (JWE), de modo que sus claims no puedan leerse sin la llave del servidor. Toda petición a un recurso protegido MUST presentar un token válido, vigente y asociado a una sesión activa.

#### Scenario: Claims no legibles
- **WHEN** se decodifica el token emitido sin la llave de cifrado
- **THEN** no es posible leer el identificador, el rol ni ningún otro claim

#### Scenario: Token de una sesión cerrada
- **WHEN** se usa un token cuya sesión ya fue cerrada
- **THEN** el sistema responde 401

### Requirement: Bloqueo por intentos fallidos
El sistema MUST bloquear al usuario después de 3 intentos fallidos consecutivos de inicio de sesión. Un inicio de sesión exitoso MUST reiniciar el contador. Solo un administrador puede desbloquearlo cambiando su estado.

#### Scenario: Tercer intento fallido
- **WHEN** un usuario falla la contraseña por tercera vez consecutiva
- **THEN** su estado pasa a bloqueado y los siguientes intentos responden 403, aun con la contraseña correcta

### Requirement: Sesiones de usuario
El sistema SHALL registrar cada inicio de sesión como una sesión con fecha de inicio, expiración y cierre. Cerrar sesión MUST invalidar el token de esa sesión. Un usuario MAY tener una sola sesión activa: iniciar sesión de nuevo MUST cerrar la anterior.

#### Scenario: Cierre de sesión
- **WHEN** un usuario autenticado llama a cerrar sesión
- **THEN** la sesión queda cerrada y su token deja de ser aceptado

### Requirement: Recuperación de contraseña
El sistema SHALL permitir solicitar la recuperación de contraseña con el correo del usuario, enviando un enlace con un token de un solo uso válido por 30 minutos. La respuesta MUST ser la misma exista o no el correo. Restablecer la contraseña MUST aplicar las mismas reglas de contraseña que el alta y MUST desbloquear al usuario si estaba bloqueado por intentos fallidos.

#### Scenario: Solicitud con correo registrado
- **WHEN** se solicita recuperar la contraseña con un correo registrado
- **THEN** el sistema responde 202 y envía un correo con el enlace de restablecimiento

#### Scenario: Token vencido o usado
- **WHEN** se intenta restablecer con un token vencido o ya usado
- **THEN** el sistema responde 400 y la contraseña no cambia

### Requirement: Perfil del usuario autenticado
El sistema SHALL exponer los datos del usuario autenticado (id, usuario, nombres, correo, identificación, rol, estado, fecha de creación y último acceso).

#### Scenario: Consulta del perfil
- **WHEN** un usuario autenticado consulta su perfil
- **THEN** recibe sus datos con el correo y la identificación descifrados
