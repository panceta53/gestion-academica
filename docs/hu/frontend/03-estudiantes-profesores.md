# Estudiantes y profesores

## HU-EST-01 — Listar estudiantes

| Campo | Valor |
|---|---|
| **Tipo** | [Usuario] |
| **Épica** | Estudiantes |
| **Prioridad** | Must |
| **Reglas que hace cumplir** | RN-08, RN-11 |
| **Dependencias** | HU-BASE-02 |
| **Estimación** | 3 pts |

### Narrativa
**Yo como** Administrador o Profesor, **quiero** consultar los estudiantes paginados, **para** encontrar a una persona sin recorrer toda la lista.

### Componentes UI
| Nivel | Pieza | Existe / Nueva | Estado |
|---|---|---|---|
| Page | `StudentsPage` (`/estudiantes`) | Nueva | `studentsResource` |
| Organism | `DataTable` (`STUDENTS_TABLE`: ID, Nombre) | HU-BASE-02 | Vacío: "No hay estudiantes registrados." |

### Lógica / Validaciones
- Orden predeterminado: nombre ascendente.
- Sin coincidencias: "No se encontraron resultados para la búsqueda."
- Con rol Profesor no existen el botón "+ Nuevo estudiante" ni la columna de acciones.

### Backend / BD
`GET /api/estudiantes`: 200, 400, 401, 500.

### Criterios de Aceptación
```gherkin
@RN-11
Escenario 1: Primera página
  Dado 128 estudiantes
  Cuando abre "/estudiantes"
  Entonces ve 10 filas y "Mostrando 1 a 10 de 128"

@RN-08
Escenario 2: Consulta del profesor
  Dado que Ana Torres inició sesión
  Cuando abre "/estudiantes"
  Entonces ve la tabla sin botones de crear, editar ni eliminar

@RN-11
Escenario 3: Búsqueda sin resultados
  Dado que no existe un estudiante llamado "Zzz"
  Cuando busca "Zzz"
  Entonces ve "No se encontraron resultados para la búsqueda."
```

### Casos de Error / Borde
- La búsqueda ignora mayúsculas y minúsculas.
- Los caracteres `%` y `_` se buscan como texto, no como comodines.
- Error 500: "Reintentar" vuelve a pedir la misma página.

### Calificación Fibonacci
| Factor | 0–3 | Justificación |
|---|---|---|
| Complejidad técnica | 1 | Configuración de la tabla existente. |
| Incertidumbre | 0 | Todo definido. |
| Volumen | 1 | Una pantalla. |
| Dependencias / riesgo | 2 | Integración con el API. |
| **Total → Puntos** | 4 → **3** | |

**Veredicto:** Lista

---

## HU-EST-02 — Gestionar estudiantes

| Campo | Valor |
|---|---|
| **Tipo** | [Usuario] |
| **Épica** | Estudiantes |
| **Prioridad** | Must |
| **Reglas que hace cumplir** | RN-01, RN-05, RN-10 |
| **Dependencias** | HU-EST-01, HU-BASE-03 |
| **Estimación** | 3 pts |

### Narrativa
**Yo como** Administrador, **quiero** mantener el registro de estudiantes (crear, editar y eliminar), **para** que las notas se asignen a personas vigentes.

### Componentes UI
| Nivel | Pieza | Existe / Nueva | Estado |
|---|---|---|---|
| Page | `StudentsPage` | HU-EST-01 | `saveStudent`, `deleteStudent` |
| Organism | `FormDialog` + `DynamicForm` (`STUDENT_FORM`) | HU-BASE-03 | "Nuevo estudiante" / "Editar estudiante" |

### Lógica / Validaciones
| Campo | Validación | Mensaje |
|---|---|---|
| Nombre | 3 a 100 caracteres sin espacios en los extremos | "El nombre debe tener entre 3 y 100 caracteres." |

| Acción | Alerta |
|---|---|
| Crear | "Estudiante creado correctamente." |
| Editar | "Estudiante actualizado correctamente." |
| Eliminar | "Estudiante eliminado correctamente." |
| Eliminar con notas (409) | "No se puede eliminar: el estudiante tiene {n} notas registradas." |

### Backend / BD
`POST /api/estudiantes` · `PUT /api/estudiantes/{id}` · `DELETE /api/estudiantes/{id}` (JSON): 201, 200, 204, 400, 401, 403, 404, 409, 500.

### Criterios de Aceptación
```gherkin
@RN-01
Escenario 1: Crear
  Dado el formulario "Nuevo estudiante"
  Cuando guarda el nombre "María Peña"
  Entonces ve "Estudiante creado correctamente."
  Y "María Peña" aparece en la tabla

@RN-01
Escenario 2: Nombre corto
  Dado el formulario "Nuevo estudiante"
  Cuando guarda el nombre "Ma"
  Entonces ve "El nombre debe tener entre 3 y 100 caracteres." y no se envía la solicitud

@RN-10
Escenario 3: Eliminar
  Dado el estudiante "María Peña" sin notas
  Cuando confirma la eliminación
  Entonces ve "Estudiante eliminado correctamente." y la fila desaparece

@RN-05
Escenario 4: Eliminación bloqueada
  Dado el estudiante "Carlos Ruiz" con 4 notas
  Cuando confirma la eliminación
  Entonces ve "No se puede eliminar: el estudiante tiene 4 notas registradas."
  Y "Carlos Ruiz" permanece en la tabla
```

### Casos de Error / Borde
- Editar un registro eliminado por otra persona: 404, se recarga la tabla.
- Un nombre con solo espacios cuenta como vacío.
- Nombres con tildes y "ñ" se guardan y se muestran sin alteración.

### Calificación Fibonacci
| Factor | 0–3 | Justificación |
|---|---|---|
| Complejidad técnica | 1 | Un campo y una regla de conflicto. |
| Incertidumbre | 1 | Supuesto GAP-02. |
| Volumen | 2 | Tres acciones. |
| Dependencias / riesgo | 1 | Integración. |
| **Total → Puntos** | 5 → **3** | |

**Veredicto:** Lista con supuestos (GAP-02)

---

## HU-PRO-01 — Listar profesores

| Campo | Valor |
|---|---|
| **Tipo** | [Usuario] |
| **Épica** | Profesores |
| **Prioridad** | Must |
| **Reglas que hace cumplir** | RN-08, RN-11 |
| **Dependencias** | HU-BASE-02, HU-EST-01 |
| **Estimación** | 2 pts |

### Narrativa
**Yo como** Administrador o Profesor, **quiero** consultar los profesores paginados, **para** ubicar quién asigna las notas.

### Componentes UI
`TeachersPage` (`/profesores`, nueva) con `DataTable` (`TEACHERS_TABLE`: ID, Nombre). Vacío: "No hay profesores registrados."

### Lógica / Validaciones
Igual que HU-EST-01: orden por nombre, búsqueda y columna de acciones solo para el Administrador.

### Backend / BD
`GET /api/profesores`: 200, 400, 401, 500.

### Criterios de Aceptación
```gherkin
@RN-11
Escenario 1: Primera página
  Dado 12 profesores
  Cuando abre "/profesores"
  Entonces ve 10 filas y "Mostrando 1 a 10 de 12"

@RN-08
Escenario 2: Consulta del profesor
  Dado que Ana Torres inició sesión
  Cuando abre "/profesores"
  Entonces no existen botones de crear, editar ni eliminar
```

### Casos de Error / Borde
- Búsqueda sin coincidencias: "No se encontraron resultados para la búsqueda."
- Error de red: "Reintentar".
- En móvil, el título de cada tarjeta es el nombre.

### Calificación Fibonacci
| Factor | 0–3 | Justificación |
|---|---|---|
| Complejidad técnica | 0 | Patrón de HU-EST-01. |
| Incertidumbre | 0 | Todo definido. |
| Volumen | 1 | Una pantalla. |
| Dependencias / riesgo | 1 | Integración. |
| **Total → Puntos** | 2 → **2** | |

**Veredicto:** Lista

---

## HU-PRO-02 — Gestionar profesores

| Campo | Valor |
|---|---|
| **Tipo** | [Usuario] |
| **Épica** | Profesores |
| **Prioridad** | Must |
| **Reglas que hace cumplir** | RN-01, RN-05, RN-10, RN-18 |
| **Dependencias** | HU-PRO-01, HU-EST-02 |
| **Estimación** | 2 pts |

### Narrativa
**Yo como** Administrador, **quiero** mantener el registro de profesores (crear, editar y eliminar), **para** asignar notas y accesos a personas vigentes.

### Componentes UI
`TeachersPage` con `FormDialog` + `DynamicForm` (`TEACHER_FORM`). "Nuevo profesor" / "Editar profesor".

### Lógica / Validaciones
| Caso | Mensaje |
|---|---|
| Nombre fuera de rango | "El nombre debe tener entre 3 y 100 caracteres." |
| Crear / editar / eliminar | "Profesor creado / actualizado / eliminado correctamente." |
| 409 por notas | "No se puede eliminar: el profesor tiene {n} notas registradas." |
| 409 por usuario | "No se puede eliminar: el profesor está vinculado a un usuario." |

### Backend / BD
`POST`, `PUT`, `DELETE /api/profesores` (JSON): 201, 200, 204, 400, 401, 403, 404, 409, 500.

### Criterios de Aceptación
```gherkin
@RN-01
Escenario 1: Editar
  Dado el profesor "Ana Tores"
  Cuando guarda el nombre "Ana Torres"
  Entonces ve "Profesor actualizado correctamente."

@RN-18
Escenario 2: Profesor con usuario
  Dado un profesor sin notas y vinculado a un usuario
  Cuando confirma la eliminación
  Entonces ve "No se puede eliminar: el profesor está vinculado a un usuario."

@RN-05
Escenario 3: Profesor con notas
  Dado el profesor "Luis Mora" con 7 notas
  Cuando confirma la eliminación
  Entonces ve "No se puede eliminar: el profesor tiene 7 notas registradas."
```

### Casos de Error / Borde
- Con notas y usuario a la vez, se informa primero el bloqueo por notas.
- 403 si el rol cambió durante la sesión.
- Cancelar la edición no modifica la fila.

### Calificación Fibonacci
| Factor | 0–3 | Justificación |
|---|---|---|
| Complejidad técnica | 0 | Patrón de HU-EST-02. |
| Incertidumbre | 1 | Supuesto GAP-02. |
| Volumen | 1 | Tres acciones repetidas. |
| Dependencias / riesgo | 1 | Integración. |
| **Total → Puntos** | 3 → **2** | |

**Veredicto:** Lista con supuestos (GAP-02)
