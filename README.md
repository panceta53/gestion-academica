# Gestión académica

Aplicación web para administrar estudiantes, profesores y notas: API REST en .NET 10, cliente en Angular 21 y base de datos PostgreSQL 17.

El [documento de instalación](docs/instalacion/INSTALACION.md) ([PDF](docs/instalacion/INSTALACION.pdf)) explica cada paso con capturas de todas las pantallas.

## Arranque en un comando

Requisito: Docker con Docker Compose (Docker Desktop en Windows o macOS).

```bash
docker compose up
```

La primera vez descarga las imágenes y compila, por lo que tarda varios minutos. Cuando termine, abra <http://localhost:8088>. La base de datos se crea con datos de ejemplo: 30 estudiantes, 2 profesores, 120 notas y 3 usuarios.

## Credenciales de demostración

| Rol | Correo | Contraseña |
|---|---|---|
| Administrador | `admin@colegio.edu.co` | `Demo1234` |
| Profesor (Ana Torres) | `ana@colegio.edu.co` | `Demo1234` |
| Profesor (Luis Mora) | `luis@colegio.edu.co` | `Demo1234` |

## Operación

| Necesidad | Comando |
|---|---|
| Usar otro puerto (PowerShell) | `$env:APP_PORT=9000; docker compose up` |
| Usar otro puerto (bash) | `APP_PORT=9000 docker compose up` |
| La red interna choca con otra (bash) | `APP_SUBNET=10.99.0.0/24 docker compose up` |
| Detener | `docker compose down` |
| Volver a los datos iniciales | `docker compose down -v` y luego `docker compose up` |
| Recompilar después de cambiar el código | `docker compose up --build` |

Sobre los secretos:

- La clave que firma las sesiones se genera al azar en cada arranque del API y no se guarda. Al reiniciar el API hay que iniciar sesión de nuevo. Para fijarla, defina `JWT_SIGNING_KEY` (mínimo 32 bytes).
- La contraseña de la base de datos (`demo-only-not-a-secret`) es **solo para demostración**. La base no publica ningún puerto. Para cambiarla, defina `POSTGRES_PASSWORD` antes del primer arranque.
- La aplicación solo escucha en el propio equipo (`127.0.0.1`).

La cookie de sesión es `Secure`. Chrome, Edge y Firefox la aceptan en `http://localhost`; para abrir la aplicación desde otro equipo o dispositivo se necesita HTTPS.

## Arranque manual, sin Docker

Requisitos: PostgreSQL 17, SDK de .NET 10 (10.0.300 o posterior) y Node 24.15 o posterior.

1. Crear la base de datos y cargarla, desde la raíz del proyecto:

   ```bash
   createdb -U postgres academic
   psql -U postgres -d academic -v ON_ERROR_STOP=1 -f database/schema.sql
   psql -U postgres -d academic -v ON_ERROR_STOP=1 -f database/seed.sql
   ```

2. Iniciar el API, que queda en <http://localhost:5281>. En PowerShell:

   ```powershell
   $env:ConnectionStrings__Academic = "Host=localhost;Database=academic;Username=postgres;Password=SU_CONTRASEÑA"
   $env:Jwt__SigningKey = "escriba-aqui-una-clave-de-al-menos-32-caracteres"
   dotnet run --project backend/src/Academic.Api --launch-profile http
   ```

   En bash:

   ```bash
   export ConnectionStrings__Academic="Host=localhost;Database=academic;Username=postgres;Password=SU_CONTRASEÑA"
   export Jwt__SigningKey="escriba-aqui-una-clave-de-al-menos-32-caracteres"
   dotnet run --project backend/src/Academic.Api --launch-profile http
   ```

3. En otra terminal, iniciar el cliente y abrir <http://localhost:4200>:

   ```bash
   cd frontend
   npm ci
   npm start
   ```

En este modo el API publica su descripción en <http://localhost:5281/scalar>. Si el puerto 4200 está ocupado, use `npm start -- --port 4300`.

## Pruebas

| Ámbito | Comando | Requisito |
|---|---|---|
| Backend: unitarias, integración y arquitectura | `dotnet test backend/Academic.slnx` | Docker (PostgreSQL temporal) |
| Frontend | `cd frontend && npm test -- --watch=false` | Node |
| API contra la aplicación levantada | Colección de [`postman/`](postman/) | Postman o Newman |

Para Postman, importe la colección y el ambiente y ejecute las carpetas en orden. Con Newman:

```bash
npx newman run postman/gestion-academica.postman_collection.json -e postman/local.postman_environment.json
```

La integración continua ([`.github/workflows/ci.yml`](.github/workflows/ci.yml)) verifica formato, compilación, pruebas, arquitectura, una cobertura mínima del 80 % en dominio y aplicación, y que el sistema arranque en contenedores.

## Estructura

```text
backend/            API (.NET 10) y sus pruebas
  src/Academic.Domain           Entidades y reglas
  src/Academic.Application      Casos de uso y puertos
  src/Academic.Infrastructure   EF Core, PostgreSQL y seguridad
  src/Academic.Api              Controladores y configuración HTTP
frontend/           Cliente Angular 21 con PrimeNG
database/           schema.sql y seed.sql
postman/            Colección y ambiente
docs/               Contexto, historias de usuario, contrato y documento de instalación
docker-compose.yml  Base de datos, API y cliente en un solo origen
```

## Arquitectura y decisiones

```text
Navegador ──> nginx (cliente Angular y proxy de /api) ──> API .NET ──> PostgreSQL
```

| Decisión | Motivo |
|---|---|
| Clean Architecture, con las dependencias verificadas por pruebas | El dominio no depende de la base de datos ni de HTTP. |
| EF Core sobre PostgreSQL; paginación, búsqueda y orden en la base | No se cargan en memoria registros que no se muestran. |
| Sesión con JWT en cookie `HttpOnly`, `Secure` y `SameSite=Strict` | El código del navegador no puede leer el token. |
| Las escrituras exigen la cabecera `X-Requested-With` | Protege contra la falsificación de solicitudes (CSRF). |
| Cliente y API en el mismo origen mediante un proxy | No se necesita CORS. |
| Contraseñas con BCrypt y límite de cinco intentos fallidos por minuto y origen | Dificulta adivinar contraseñas. |
| El proxy sobrescribe `X-Forwarded-For` y el API solo confía en su red | Un cliente no puede falsear su dirección para evadir el límite. |
| Errores en formato Problem Details (RFC 9457) | Cualquier cliente los interpreta igual. |
| Componentes propios de tabla, formulario, diálogo y asistente | Todas las pantallas se comportan igual sin repetir código. |

El detalle está en [`docs/CONTEXT.MD`](docs/CONTEXT.MD) y el contrato del API en [`docs/CONTRATOS.yaml`](docs/CONTRATOS.yaml).

## Lo que va más allá del enunciado

- Inicio de sesión con los roles Administrador y Profesor.
- Administración de usuarios: creación con asistente por pasos, activación y desactivación.
- Panel con totales y promedios.
- Búsqueda, filtros y ordenamiento en el servidor, conservados en la dirección de la página.
- Diseño adaptable a teléfono.
- Arranque en un comando, integración continua, colección de Postman y pruebas automatizadas de backend y frontend.

## Supuestos y limitaciones

- La escala de notas es de 0,00 a 5,00.
- No se eliminan estudiantes ni profesores con notas; no hay borrado en cascada.
- La sesión dura 60 minutos y no se renueva.
- La búsqueda no distingue mayúsculas, pero sí tildes: «Maria» no encuentra «María».
- El conteo de intentos fallidos vive en la memoria de cada instancia del API.
- Con Docker Desktop, todos los navegadores del equipo llegan con la misma dirección interna y comparten ese límite.
