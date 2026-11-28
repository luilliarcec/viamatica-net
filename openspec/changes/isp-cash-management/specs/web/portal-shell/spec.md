# Spec Delta

## Purpose

Definir el comportamiento transversal del portal web: acceso, navegación por rol, protección de rutas, comunicación con la API y retroalimentación al usuario.

## ADDED Requirements

### Requirement: Pantalla de inicio de sesión
El portal SHALL mostrar un formulario de inicio de sesión que valide los campos (obligatorios y longitudes) antes de llamar a la API y deshabilite el envío mientras haya errores. SHALL ofrecer la opción de recuperar la contraseña por correo y restablecerla desde el enlace recibido.

#### Scenario: Campos vacíos
- **WHEN** el usuario intenta ingresar sin escribir la contraseña
- **THEN** el portal muestra el error en el campo y no llama a la API

#### Scenario: Recuperación de contraseña
- **WHEN** el usuario solicita recuperar su contraseña con su correo
- **THEN** el portal muestra un mensaje de confirmación genérico

### Requirement: Navegación desde el menú de la base de datos
Después de iniciar sesión, el portal SHALL construir el menú lateral con las opciones que la API devuelve para el rol del usuario, y SHALL abrir la pantalla de bienvenida.

#### Scenario: Menú del administrador
- **WHEN** un administrador inicia sesión
- **THEN** el menú lateral muestra las opciones devueltas por la API para su rol

### Requirement: Rutas modulares y protegidas
Cada funcionalidad SHALL ser un módulo cargado de forma diferida por el enrutador. Las rutas privadas MUST requerir sesión iniciada, y las rutas de cada rol MUST negar el acceso a otros roles redirigiendo a la bienvenida. La pantalla de inicio de sesión MUST redirigir a la bienvenida si ya hay sesión.

#### Scenario: Cajero entra a una ruta de administrador
- **WHEN** un cajero navega manualmente a la URL del dashboard
- **THEN** el portal no carga el módulo y lo redirige a la bienvenida

#### Scenario: Sin sesión
- **WHEN** un visitante sin sesión abre una ruta privada
- **THEN** el portal lo redirige al inicio de sesión

### Requirement: Interceptor HTTP
Toda petición a la API MUST pasar por un interceptor que adjunte el token, un identificador de petición y las cabeceras comunes. Una respuesta 401 MUST cerrar la sesión local y llevar al inicio de sesión.

#### Scenario: Token vencido
- **WHEN** la API responde 401 a una petición
- **THEN** el portal borra la sesión local y muestra el inicio de sesión con un aviso

### Requirement: Mensajes y estado de carga
El portal SHALL mostrar un mensaje de éxito tras cada operación exitosa, un mensaje de error legible (con los errores de validación de la API) cuando falle, y un indicador de carga mientras haya peticiones en curso.

#### Scenario: Error de validación de la API
- **WHEN** la API responde 400 con errores por campo
- **THEN** el portal muestra un mensaje de error con esos detalles
