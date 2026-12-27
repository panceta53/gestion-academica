# Base del backend

## Arquitectura común

```
backend/
├── src/
│   ├── Academic.Domain/          entities, invariants (no dependencies)
│   ├── Academic.Application/     commands, queries, handlers, validators, ports, Result
│   ├── Academic.Infrastructure/  EF Core, Npgsql, migrations, security
│   └── Academic.Api/             controllers, auth, Problem Details, OpenAPI + Scalar
└── tests/                        unit, integration (Testcontainers), architecture
```

Dependencias: `Api → Application → Domain`; `Infrastructure → Application`. `Api` referencia `Infrastructure` solo para registrar la inyección de dependencias.

**Errores (Problem Details).** Un único manejador global traduce el `Result` de Application y las excepciones: 400 validación (`errors` por campo) · 401 · 403 · 404 · 409 (`detail`) · 429 · 500 sin detalles internos.

---

## HU-BE-BASE-01 — Armar la solución y los servicios transversales

| Campo | Valor |
|---|---|
| **Tipo** | [Técnica] |
| **Épica** | Base |
| **Prioridad** | Must |
| **Reglas que hace cumplir** | RN-11 |
| **Dependencias** | Ninguna |
| **Estimación** | 5 pts |

### Narrativa
**Como** sistema, **necesito** una solución por capas con errores, validación y paginación comunes, **para** que cada recurso se construya de la misma forma.

### Backend / BD
| Capa | Elemento | Responsabilidad |
|---|---|---|
| Application | `ICommandHandler`, `IQueryHandler`, decorador de validación | Casos de uso registrados por inyección de dependencias |
| Application | `PageRequest`, `PagedResult<T>` | Tamaños 10, 25 y 50 (RN-11) |
| Infrastructure | `ToPagedResultAsync` | `Count`, `Skip` y `Take` en la base, solo sobre consultas ordenadas |
| Api | Manejador global de errores | Problem Details |
| Api | `GET /health`, OpenAPI y Scalar | Salud y documentación |

### Criterios de Aceptación
```gherkin
@RN-11
Escenario 1: Tamaño de página no permitido
  Dado el API en ejecución
  Cuando se solicita "GET /api/estudiantes?tamanioPagina=1000"
  Entonces responde 400 con errors.tamanioPagina ["El tamaño de página debe ser 10, 25 o 50."]

@RN-11
Escenario 2: Error no controlado
  Dado una falla de conexión con la base de datos
  Cuando se consulta un listado
  Entonces responde 500 con title "Ocurrió un error inesperado."
  Y la respuesta no incluye la traza ni datos de conexión
```

### Casos de Error / Borde
- `pagina=0` o negativa: 400.
- `ordenarPor` fuera de la lista permitida: 400; nunca se interpola en una consulta.
- Cuerpo JSON mal formado: 400.
- Página posterior a la última: 200 con `items` vacío.

### Notas
- **ADR:** interfaces propias para los casos de uso, sin MediatR (sus versiones recientes exigen licencia comercial) y sin repositorios genéricos.
- Scalar se habilita en desarrollo y en la demostración local.

### Calificación Fibonacci
| Factor | 0–3 | Justificación |
|---|---|---|
| Complejidad técnica | 2 | Decoradores, errores y paginación. |
| Incertidumbre | 0 | Todo definido. |
| Volumen | 3 | Cuatro proyectos y servicios comunes. |
| Dependencias / riesgo | 2 | Todo depende de ella. |
| **Total → Puntos** | 7 → **5** | |

**Veredicto:** Lista

---

## HU-BE-BASE-02 — Crear la base de datos, el script SQL y los datos semilla

| Campo | Valor |
|---|---|
| **Tipo** | [Técnica] |
| **Épica** | Base |
| **Prioridad** | Must |
| **Reglas que hace cumplir** | RN-03, RN-04, RN-05, RN-06 |
| **Dependencias** | HU-BE-BASE-01 |
| **Estimación** | 5 pts |

### Narrativa
**Como** sistema, **necesito** el esquema con sus restricciones, **para** que la integridad de los datos no dependa solo del código.

### Backend / BD
Entidades en C#: `Student`, `Teacher`, `Grade`, `User`. Las tablas y columnas usan los nombres del enunciado.

| Tabla | Columna | Tipo | Nulo | Restricción |
|---|---|---|---|---|
| Estudiante | id | int identity | No | PK |
| | nombre | varchar(100) | No | |
| Profesor | id | int identity | No | PK |
| | nombre | varchar(100) | No | |
| Nota | id | int identity | No | PK |
| | nombre | varchar(100) | No | |
| | idProfesor | int | No | FK → Profesor(id), Restrict, índice |
| | idEstudiante | int | No | FK → Estudiante(id), Restrict, índice |
| | valor | numeric(3,2) | No | CHECK entre 0 y 5 |
| | — | — | — | Índice único (idEstudiante, idProfesor, lower(nombre)) |
| Usuario | id | int identity | No | PK |
| | correo | varchar(254) | No | Único; se guarda en minúsculas |
| | contrasenaHash | varchar(100) | No | |
| | rol | varchar(20) | No | CHECK: Administrador o Profesor |
| | idProfesor | int | Sí | FK → Profesor(id), Restrict, único; obligatorio solo si el rol es Profesor |
| | activo | boolean | No | Predeterminado `true` |

- Migraciones de EF Core. El índice único sobre `lower(nombre)` se declara con SQL dentro de la migración.
- Entregable `database/schema.sql`, generado con `dotnet ef migrations script --idempotent`, y `database/seed.sql` con datos de ejemplo.
- Semilla: un administrador, dos profesores con usuario, 30 estudiantes y 120 notas, suficiente para demostrar la paginación.

### Criterios de Aceptación
```gherkin
@RN-04
Escenario 1: Llave foránea
  Dado una base recién migrada
  Cuando se inserta una nota con idEstudiante inexistente
  Entonces la base rechaza la inserción

@RN-06
Escenario 2: Índice único
  Dado la nota "Parcial 1" del estudiante 1 con el profesor 1
  Cuando se inserta "parcial 1" para la misma pareja
  Entonces la base rechaza la inserción

@RN-05
Escenario 3: Sin borrado en cascada
  Dado un estudiante con notas
  Cuando se intenta eliminar desde SQL
  Entonces la base rechaza la eliminación y las notas permanecen
```

### Casos de Error / Borde
- Ejecutar el script dos veces no falla ni duplica el esquema.
- Ejecutar la semilla sobre datos existentes no duplica registros.
- Los nombres con tildes y "ñ" se conservan (UTF-8).
- El API espera a que la base esté disponible antes de migrar.

### Notas
`numeric(3,2)` redondea valores con más decimales; por eso el validador los rechaza antes (HU-BE-NOT-02). Las contraseñas de la semilla son solo de demostración y se documentan como tales.

### Calificación Fibonacci
| Factor | 0–3 | Justificación |
|---|---|---|
| Complejidad técnica | 2 | Restricciones e índice por expresión. |
| Incertidumbre | 0 | Todo definido. |
| Volumen | 2 | Cuatro tablas, script y semilla. |
| Dependencias / riesgo | 2 | Base de todos los recursos. |
| **Total → Puntos** | 6 → **5** | |

**Veredicto:** Lista
