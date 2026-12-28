# Gestión académica — Documento de instalación

Aplicación web para administrar estudiantes, profesores y notas, con API REST en .NET 10, cliente Angular 21 y base de datos PostgreSQL 17.

## 1. Requisitos

| Forma de instalación | Requisitos |
|---|---|
| Con Docker (recomendada) | Docker con Docker Compose (Docker Desktop en Windows o macOS), conexión a internet la primera vez y el puerto 8088 libre. |
| Manual | PostgreSQL 17, SDK de .NET 10 (10.0.300 o posterior) y Node 24.15 o posterior. |

Navegador: Chrome, Edge o Firefox actualizados.

## 2. Instalación con Docker

1. Descomprima el archivo ZIP (o clone el repositorio).
2. Abra una terminal en la carpeta que contiene `docker-compose.yml`.
3. Ejecute:

   ```bash
   docker compose up
   ```

4. Espere a que los tres servicios (`db`, `api` y `web`) estén en marcha. La primera vez tarda varios minutos.
5. Abra <http://localhost:8088>.

La base de datos se crea con las tablas y los datos de ejemplo de `database/schema.sql` y `database/seed.sql`: 30 estudiantes, 2 profesores, 120 notas y 3 usuarios.

### 2.1. Usuarios de demostración

| Rol | Correo | Contraseña |
|---|---|---|
| Administrador | `admin@colegio.edu.co` | `Demo1234` |
| Profesor (Ana Torres) | `ana@colegio.edu.co` | `Demo1234` |
| Profesor (Luis Mora) | `luis@colegio.edu.co` | `Demo1234` |

### 2.2. Cambiar el puerto

Si el puerto 8088 está ocupado, elija otro antes de arrancar.

PowerShell:

```powershell
$env:APP_PORT=9000; docker compose up
```

bash:

```bash
APP_PORT=9000 docker compose up
```

Si Docker informa que la red interna se superpone con otra, defina de la misma manera `APP_SUBNET`, por ejemplo `10.99.0.0/24`.

### 2.3. Detener y reiniciar

| Necesidad | Comando |
|---|---|
| Detener la aplicación | `docker compose down` |
| Borrar los datos y volver a los de ejemplo | `docker compose down -v` |
| Recompilar después de cambiar el código | `docker compose up --build` |

La clave que firma las sesiones se genera al azar en cada arranque del API: después de reiniciar hay que volver a iniciar sesión. La contraseña de la base de datos incluida en `docker-compose.yml` es solo para demostración y la base no publica ningún puerto.

## 3. Instalación manual, sin Docker

1. Desde la carpeta del proyecto, cree la base de datos y cárguela:

   ```bash
   createdb -U postgres academic
   psql -U postgres -d academic -v ON_ERROR_STOP=1 -f database/schema.sql
   psql -U postgres -d academic -v ON_ERROR_STOP=1 -f database/seed.sql
   ```

2. Inicie el API (PowerShell):

   ```powershell
   $env:ConnectionStrings__Academic = "Host=localhost;Database=academic;Username=postgres;Password=SU_CONTRASEÑA"
   $env:Jwt__SigningKey = "escriba-aqui-una-clave-de-al-menos-32-caracteres"
   dotnet run --project backend/src/Academic.Api --launch-profile http
   ```

   En bash use `export NOMBRE="valor"` para las dos variables.

3. En otra terminal, inicie el cliente:

   ```bash
   cd frontend
   npm ci
   npm start
   ```

4. Abra <http://localhost:4200>. Si ese puerto está ocupado, use `npm start -- --port 4300`.

## 4. Recorrido como administrador

El menú lateral lleva a cada pantalla. Cada creación, edición y eliminación muestra una alerta con el resultado, y toda eliminación pide confirmación.

### 4.1. Inicio de sesión

<figure>
  <img src="img/01-inicio-sesion.png" alt="Inicio de sesión" width="800">
  <figcaption>Inicio de sesión</figcaption>
</figure>

<figure>
  <img src="img/02-inicio-sesion-error.png" alt="Aviso cuando las credenciales no son correctas. Cinco intentos fallidos en un minuto bloquean nuevos intentos" width="800">
  <figcaption>Aviso cuando las credenciales no son correctas. Cinco intentos fallidos en un minuto bloquean nuevos intentos</figcaption>
</figure>

### 4.2. Panel

<figure>
  <img src="img/03-panel-administrador.png" alt="Panel con totales, promedio general y mejores y más bajos promedios" width="800">
  <figcaption>Panel con totales, promedio general y mejores y más bajos promedios</figcaption>
</figure>

### 4.3. Estudiantes

La tabla permite buscar, ordenar y elegir 10, 25 o 50 registros por página.

<figure>
  <img src="img/04-estudiantes.png" alt="Listado paginado de estudiantes" width="800">
  <figcaption>Listado paginado de estudiantes</figcaption>
</figure>

<figure>
  <img src="img/05-estudiante-validacion.png" alt="Validación del formulario" width="800">
  <figcaption>Validación del formulario</figcaption>
</figure>

<figure>
  <img src="img/06-estudiante-nuevo.png" alt="Creación de un estudiante" width="800">
  <figcaption>Creación de un estudiante</figcaption>
</figure>

<figure>
  <img src="img/07-estudiante-creado.png" alt="Alerta de creación" width="800">
  <figcaption>Alerta de creación</figcaption>
</figure>

<figure>
  <img src="img/08-estudiante-editar.png" alt="Edición de un estudiante" width="800">
  <figcaption>Edición de un estudiante</figcaption>
</figure>

<figure>
  <img src="img/09-estudiante-actualizado.png" alt="Alerta de actualización" width="800">
  <figcaption>Alerta de actualización</figcaption>
</figure>

<figure>
  <img src="img/10-estudiante-confirmar-eliminacion.png" alt="Confirmación antes de eliminar" width="800">
  <figcaption>Confirmación antes de eliminar</figcaption>
</figure>

<figure>
  <img src="img/11-estudiante-eliminado.png" alt="Alerta de eliminación" width="800">
  <figcaption>Alerta de eliminación</figcaption>
</figure>

<figure>
  <img src="img/12-busqueda-sin-resultados.png" alt="Búsqueda sin resultados" width="800">
  <figcaption>Búsqueda sin resultados</figcaption>
</figure>

<figure>
  <img src="img/13-estudiante-con-notas.png" alt="No se puede eliminar un estudiante con notas" width="800">
  <figcaption>No se puede eliminar un estudiante con notas</figcaption>
</figure>

### 4.4. Profesores

<figure>
  <img src="img/14-profesores.png" alt="Listado de profesores" width="800">
  <figcaption>Listado de profesores</figcaption>
</figure>

<figure>
  <img src="img/15-profesor-nuevo.png" alt="Creación de un profesor" width="800">
  <figcaption>Creación de un profesor</figcaption>
</figure>

<figure>
  <img src="img/16-profesor-creado.png" alt="Alerta de creación" width="800">
  <figcaption>Alerta de creación</figcaption>
</figure>

<figure>
  <img src="img/17-profesor-con-notas.png" alt="No se puede eliminar un profesor con notas" width="800">
  <figcaption>No se puede eliminar un profesor con notas</figcaption>
</figure>

### 4.5. Notas

El valor va de 0,00 a 5,00. El listado se filtra por estudiante, profesor y rango de valores.

<figure>
  <img src="img/18-notas.png" alt="Listado de notas" width="800">
  <figcaption>Listado de notas</figcaption>
</figure>

<figure>
  <img src="img/19-nota-nueva.png" alt="Creación de una nota" width="800">
  <figcaption>Creación de una nota</figcaption>
</figure>

<figure>
  <img src="img/20-nota-creada.png" alt="Alerta de creación" width="800">
  <figcaption>Alerta de creación</figcaption>
</figure>

<figure>
  <img src="img/21-nota-editar.png" alt="Edición de una nota" width="800">
  <figcaption>Edición de una nota</figcaption>
</figure>

<figure>
  <img src="img/22-nota-confirmar-eliminacion.png" alt="Confirmación antes de eliminar una nota" width="800">
  <figcaption>Confirmación antes de eliminar una nota</figcaption>
</figure>

<figure>
  <img src="img/23-notas-filtradas.png" alt="Notas filtradas por estudiante y rango de valores" width="800">
  <figcaption>Notas filtradas por estudiante y rango de valores</figcaption>
</figure>

### 4.6. Usuarios

Solo el administrador ve esta pantalla. Un usuario nuevo se crea en tres pasos; los usuarios no se eliminan, se desactivan.

<figure>
  <img src="img/24-usuarios.png" alt="Listado de usuarios" width="800">
  <figcaption>Listado de usuarios</figcaption>
</figure>

<figure>
  <img src="img/25-usuario-paso-cuenta.png" alt="Paso 1: cuenta" width="800">
  <figcaption>Paso 1: cuenta</figcaption>
</figure>

<figure>
  <img src="img/26-usuario-paso-rol.png" alt="Paso 2: rol y profesor vinculado" width="800">
  <figcaption>Paso 2: rol y profesor vinculado</figcaption>
</figure>

<figure>
  <img src="img/27-usuario-paso-revision.png" alt="Paso 3: revisión" width="800">
  <figcaption>Paso 3: revisión</figcaption>
</figure>

<figure>
  <img src="img/28-usuario-creado.png" alt="Alerta de creación" width="800">
  <figcaption>Alerta de creación</figcaption>
</figure>

<figure>
  <img src="img/29-usuario-confirmar-desactivar.png" alt="Confirmación para desactivar" width="800">
  <figcaption>Confirmación para desactivar</figcaption>
</figure>

<figure>
  <img src="img/30-usuario-desactivado.png" alt="Usuario desactivado" width="800">
  <figcaption>Usuario desactivado</figcaption>
</figure>

<figure>
  <img src="img/31-usuario-editar-propio.png" alt="El administrador no puede cambiar su propio rol" width="800">
  <figcaption>El administrador no puede cambiar su propio rol</figcaption>
</figure>

## 5. Recorrido como profesor

El profesor consulta estudiantes y profesores, y gestiona únicamente sus propias notas. No ve la pantalla de usuarios.

<figure>
  <img src="img/32-panel-profesor.png" alt="Panel del profesor, calculado sobre sus notas" width="800">
  <figcaption>Panel del profesor, calculado sobre sus notas</figcaption>
</figure>

<figure>
  <img src="img/33-estudiantes-profesor.png" alt="Estudiantes, solo consulta" width="800">
  <figcaption>Estudiantes, solo consulta</figcaption>
</figure>

<figure>
  <img src="img/34-profesores-profesor.png" alt="Profesores, solo consulta" width="800">
  <figcaption>Profesores, solo consulta</figcaption>
</figure>

<figure>
  <img src="img/35-notas-profesor.png" alt="Notas propias" width="800">
  <figcaption>Notas propias</figcaption>
</figure>

<figure>
  <img src="img/36-nota-nueva-profesor.png" alt="Creación de una nota propia" width="800">
  <figcaption>Creación de una nota propia</figcaption>
</figure>

<figure>
  <img src="img/37-nota-creada-profesor.png" alt="Alerta de creación" width="800">
  <figcaption>Alerta de creación</figcaption>
</figure>

<figure>
  <img src="img/38-nota-duplicada.png" alt="No se admite una nota repetida para el mismo estudiante y profesor" width="800">
  <figcaption>No se admite una nota repetida para el mismo estudiante y profesor</figcaption>
</figure>

<figure>
  <img src="img/39-notas-sin-permiso.png" alt="Aviso al pedir las notas de otro profesor" width="800">
  <figcaption>Aviso al pedir las notas de otro profesor</figcaption>
</figure>

## 6. Sin conexión con el servidor

<figure>
  <img src="img/40-sin-conexion.png" alt="Pantalla que permite reintentar cuando no se puede verificar la sesión" width="800">
  <figcaption>Pantalla que permite reintentar cuando no se puede verificar la sesión</figcaption>
</figure>

## 7. Vista en teléfono

Por debajo de 768 píxeles de ancho el menú se pliega y las tablas se muestran como acordeón.

<div class="phones">
<figure>
  <img src="img/41-movil-inicio-sesion.png" alt="Inicio de sesión" width="260">
  <figcaption>Inicio de sesión</figcaption>
</figure>
<figure>
  <img src="img/42-movil-panel.png" alt="Panel" width="260">
  <figcaption>Panel</figcaption>
</figure>
<figure>
  <img src="img/43-movil-menu.png" alt="Menú abierto" width="260">
  <figcaption>Menú abierto</figcaption>
</figure>
</div>

<div class="phones">
<figure>
  <img src="img/44-movil-estudiantes.png" alt="Estudiantes" width="260">
  <figcaption>Estudiantes</figcaption>
</figure>
<figure>
  <img src="img/45-movil-estudiantes-acordeon.png" alt="Registro desplegado" width="260">
  <figcaption>Registro desplegado</figcaption>
</figure>
<figure>
  <img src="img/46-movil-formulario.png" alt="Formulario" width="260">
  <figcaption>Formulario</figcaption>
</figure>
</div>

<div class="phones">
<figure>
  <img src="img/47-movil-alerta.png" alt="Alerta de creación" width="260">
  <figcaption>Alerta de creación</figcaption>
</figure>
<figure>
  <img src="img/48-movil-profesores.png" alt="Profesores" width="260">
  <figcaption>Profesores</figcaption>
</figure>
<figure>
  <img src="img/49-movil-notas.png" alt="Notas" width="260">
  <figcaption>Notas</figcaption>
</figure>
</div>

<div class="phones">
<figure>
  <img src="img/50-movil-notas-acordeon.png" alt="Detalle de una nota" width="260">
  <figcaption>Detalle de una nota</figcaption>
</figure>
<figure>
  <img src="img/51-movil-nota-formulario.png" alt="Formulario de nota" width="260">
  <figcaption>Formulario de nota</figcaption>
</figure>
<figure>
  <img src="img/52-movil-usuarios.png" alt="Usuarios" width="260">
  <figcaption>Usuarios</figcaption>
</figure>
</div>

<div class="phones">
<figure>
  <img src="img/53-movil-asistente.png" alt="Asistente de usuario" width="260">
  <figcaption>Asistente de usuario</figcaption>
</figure>
</div>

Las capturas de teléfono se tomaron con la emulación de dispositivos del navegador. La aplicación solo escucha en el propio equipo, así que para abrirla desde un teléfono real habría que publicarla con HTTPS.

## 8. Problemas frecuentes

| Problema | Solución |
|---|---|
| `port is already allocated` | Cambie el puerto (sección 2.2). |
| `Pool overlaps with other one on this address space` | Defina `APP_SUBNET` con otra red (sección 2.2). |
| «Demasiados intentos» al iniciar sesión | Espere un minuto. |
| Cambió `seed.sql` y no se ven los cambios | Ejecute `docker compose down -v` y arranque de nuevo. |
| El inicio de sesión no se mantiene | Abra la aplicación en `http://localhost`, no por la dirección IP de red del equipo. |
