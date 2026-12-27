# Estudiantes y profesores

## HU-BE-EST-01 — Exponer el recurso de estudiantes

| Campo | Valor |
|---|---|
| **Tipo** | [Usuario] |
| **Épica** | Estudiantes |
| **Prioridad** | Must |
| **Reglas que hace cumplir** | RN-01, RN-05, RN-08 |
| **Dependencias** | HU-BE-AUT-01 |
| **Estimación** | 5 pts |

**Da servicio a:** HU-EST-01, HU-EST-02.

### Narrativa
**Yo como** Administrador, **quiero** un recurso de estudiantes con sus operaciones, **para** mantener el registro desde cualquier cliente.

### Backend / BD
| Capa | Elemento | Responsabilidad |
|---|---|---|
| Domain | `Student` | Nombre recortado de 3 a 100 caracteres (RN-01) |
| Application | `ListStudentsQuery`, `GetStudentQuery` | Proyección a DTO, `AsNoTracking` |
| Application | Crear, editar y eliminar | RN-05 cuenta las notas |
| Api | `/api/estudiantes` | Escritura solo Administrador (RN-08) |

Consulta: filtro con `EF.Functions.ILike` (escapando `%` y `_`), orden por `nombre` o `id` con desempate por `id`, y paginación, todo en la base.

### Matriz de status
| Endpoint | Situación | Status | Mensaje |
|---|---|---|---|
| GET lista / uno | Con sesión | 200 | — |
| POST | Válido | 201 + Location | — |
| PUT | Válido | 200 | — |
| DELETE | Sin notas | 204 | — |
| DELETE | Con notas | 409 | "No se puede eliminar: el estudiante tiene {n} notas registradas." |
| POST, PUT | Nombre inválido | 400 | "El nombre debe tener entre 3 y 100 caracteres." |
| Escrituras | Rol Profesor | 403 | "No tiene permisos para realizar esta acción." |
| GET, PUT, DELETE | No existe | 404 | "El registro ya no existe." |

### Criterios de Aceptación
```gherkin
@RN-01
Escenario 1: Crear
  Dado un administrador con sesión
  Cuando envía POST con nombre "  María Peña  "
  Entonces responde 201 con nombre "María Peña"

@RN-05
Escenario 2: Eliminación bloqueada
  Dado el estudiante 1 con 4 notas
  Cuando envía DELETE /api/estudiantes/1
  Entonces responde 409 indicando 4 notas y el estudiante permanece

@RN-08
Escenario 3: Profesor sin permiso
  Dado un profesor con sesión
  Cuando envía POST /api/estudiantes
  Entonces responde 403 y no se crea el registro
```

### Casos de Error / Borde
- Una nota creada entre el conteo y el borrado: la llave foránea lo impide y se responde 409.
- `busqueda=%` devuelve solo nombres que contienen ese carácter.
- `id` no numérico: 404.
- Dos ediciones simultáneas: prevalece la última (se documenta como limitación).

### Calificación Fibonacci
| Factor | 0–3 | Justificación |
|---|---|---|
| Complejidad técnica | 2 | Búsqueda segura y conflicto de borrado. |
| Incertidumbre | 1 | Supuesto GAP-02. |
| Volumen | 3 | Cinco endpoints. |
| Dependencias / riesgo | 1 | Autenticación. |
| **Total → Puntos** | 7 → **5** | |

**Veredicto:** Lista con supuestos (GAP-02)

---

## HU-BE-PRO-01 — Exponer el recurso de profesores

| Campo | Valor |
|---|---|
| **Tipo** | [Usuario] |
| **Épica** | Profesores |
| **Prioridad** | Must |
| **Reglas que hace cumplir** | RN-01, RN-05, RN-08, RN-18 |
| **Dependencias** | HU-BE-EST-01 |
| **Estimación** | 3 pts |

**Da servicio a:** HU-PRO-01, HU-PRO-02.

### Narrativa
**Yo como** Administrador, **quiero** un recurso de profesores con sus operaciones, **para** asignar notas y accesos a personas vigentes.

### Backend / BD
Misma estructura que HU-BE-EST-01 sobre `Teacher` y la tabla `Profesor`. Añade el filtro `sinUsuario` y la comprobación del usuario vinculado.

### Matriz de status
Igual que estudiantes, con estos conflictos en DELETE:

| Situación | Status | Mensaje |
|---|---|---|
| Con notas | 409 | "No se puede eliminar: el profesor tiene {n} notas registradas." |
| Vinculado a un usuario | 409 | "No se puede eliminar: el profesor está vinculado a un usuario." |

### Criterios de Aceptación
```gherkin
@RN-18
Escenario 1: Vinculado a usuario
  Dado el profesor 2 sin notas y con usuario
  Cuando envía DELETE /api/profesores/2
  Entonces responde 409 con el motivo y el profesor permanece

@RN-05
Escenario 2: Con notas y usuario
  Dado el profesor 1 con 7 notas y usuario
  Cuando envía DELETE /api/profesores/1
  Entonces responde 409 informando las 7 notas

@RN-01
Escenario 3: Filtrar sin usuario
  Dado tres profesores, dos con usuario
  Cuando consulta con sinUsuario=true
  Entonces responde 200 con un solo registro
```

### Casos de Error / Borde
- `sinUsuario` se combina con la búsqueda y la paginación.
- Eliminar dos veces el mismo registro: 204 y luego 404.
- Profesor con rol Profesor consultando: 200.

### Calificación Fibonacci
| Factor | 0–3 | Justificación |
|---|---|---|
| Complejidad técnica | 1 | Patrón existente más una regla. |
| Incertidumbre | 1 | Supuesto GAP-02. |
| Volumen | 2 | Cinco endpoints repetidos. |
| Dependencias / riesgo | 1 | Usuarios. |
| **Total → Puntos** | 5 → **3** | |

**Veredicto:** Lista con supuestos (GAP-02)
