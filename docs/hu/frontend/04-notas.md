# Notas

## HU-NOT-01 — Listar y filtrar notas

| Campo | Valor |
|---|---|
| **Tipo** | [Usuario] |
| **Épica** | Notas |
| **Prioridad** | Must |
| **Reglas que hace cumplir** | RN-07, RN-11 |
| **Dependencias** | HU-BASE-02, HU-EST-01, HU-PRO-01 |
| **Estimación** | 5 pts |

### Narrativa
**Yo como** Administrador o Profesor, **quiero** filtrar las notas por estudiante, profesor y rango de valor, **para** revisar el desempeño sin buscar fila por fila.

### Componentes UI
| Nivel | Pieza | Existe / Nueva | Estado |
|---|---|---|---|
| Page | `GradesPage` (`/notas`) | Nueva | `gradesResource` |
| Organism | `DataTable` (`GRADES_TABLE`: Nota, Estudiante, Profesor, Valor) | HU-BASE-02 | Vacío: "No hay notas registradas." |
| Molecule | `FilterBar`: estudiante y profesor con búsqueda; valor mínimo y máximo | HU-BASE-02 | Cargando opciones |
| Atom | `GradeTag` | Nueva | Verde desde 3.00, rojo por debajo |

### Lógica / Validaciones
- Los selectores de filtro consultan al API al escribir (10 opciones por consulta).
- Valor mínimo y máximo son opcionales e incluyentes, admiten coma o punto y se aplican 300 ms después de escribir.
- Con un valor inválido, o mínimo mayor que máximo, se muestra el motivo y no se consulta.
- Con rol Profesor no existen la columna ni el filtro de profesor.
- Orden predeterminado: las más recientes primero (el id no se muestra).
- El valor se muestra con dos decimales.

### Backend / BD
`GET /api/notas?idEstudiante&idProfesor&valorMin&valorMax&busqueda&ordenarPor&direccion&pagina&tamanioPagina`: 200, 400, 401, 403, 500.

### Criterios de Aceptación
```gherkin
@RN-11
Escenario 1: Filtrar por estudiante
  Dado 640 notas, 6 de ellas de "Carlos Ruiz"
  Cuando filtra por "Carlos Ruiz"
  Entonces ve 6 filas y "Mostrando 1 a 6 de 6"

@RN-07
Escenario 2: Vista del profesor
  Dado que Ana Torres tiene 40 notas
  Cuando abre "/notas"
  Entonces el total es 40 y no hay filtro de profesor

@RN-11
Escenario 3: Limpiar filtros
  Dado un filtro de estudiante aplicado
  Cuando pulsa "Limpiar filtros"
  Entonces ve el listado completo en la página 1

@RN-11
Escenario 4: Quién está perdiendo
  Dado el listado de notas
  Cuando escribe "2,99" como valor máximo
  Entonces ve solo las notas de 2.99 o menor, desde la página 1

@RN-03
Escenario 5: Rango inválido
  Dado un valor máximo de "3"
  Cuando escribe "4" como valor mínimo
  Entonces ve "El valor mínimo no puede ser mayor que el máximo." y no se consulta
```

### Casos de Error / Borde
- Un profesor que añade `idProfesor` ajeno en la URL recibe el aviso de falta de permisos y ningún dato.
- Recargar con filtros en la URL restaura los selectores con sus nombres.
- Combinar búsqueda y filtros los aplica todos a la vez.
- El rango queda en la URL; un valor inválido en la URL se descarta, y un rango invertido descarta ambos.
- En móvil, el título de la tarjeta es "nota · estudiante" con el valor a la derecha.

### Calificación Fibonacci
| Factor | 0–3 | Justificación |
|---|---|---|
| Complejidad técnica | 2 | Filtros remotos y variación por rol. |
| Incertidumbre | 0 | Todo definido. |
| Volumen | 2 | Pantalla, filtros y etiqueta. |
| Dependencias / riesgo | 2 | Tres recursos. |
| **Total → Puntos** | 6 → **5** | |

**Veredicto:** Lista

---

## HU-NOT-02 — Gestionar notas

| Campo | Valor |
|---|---|
| **Tipo** | [Usuario] |
| **Épica** | Notas |
| **Prioridad** | Must |
| **Reglas que hace cumplir** | RN-02, RN-03, RN-04, RN-06, RN-07, RN-10 |
| **Dependencias** | HU-NOT-01, HU-BASE-03 |
| **Estimación** | 8 pts |

### Narrativa
**Yo como** Administrador o Profesor, **quiero** registrar y corregir notas (crear, editar y eliminar), **para** que la calificación de cada estudiante esté al día.

### Componentes UI
| Nivel | Pieza | Existe / Nueva | Estado |
|---|---|---|---|
| Page | `GradesPage` | HU-NOT-01 | `saveGrade`, `deleteGrade` |
| Organism | `FormDialog` + `DynamicForm` (`GRADE_FORM`) | HU-BASE-03 | "Nueva nota" / "Editar nota" |
| Molecule | Selector remoto (p-autocomplete) | Campo nuevo de `DynamicForm` | Cargando y "Sin resultados" |

### Lógica / Validaciones
| Campo | Validación | Mensaje |
|---|---|---|
| Nombre de la nota | 3 a 100 caracteres | "El nombre debe tener entre 3 y 100 caracteres." |
| Estudiante | Elegido de la lista | "Seleccione un estudiante." |
| Profesor (solo Administrador) | Elegido de la lista | "Seleccione un profesor." |
| Valor | 0.00 a 5.00, dos decimales | "El valor debe estar entre 0.00 y 5.00." |

| Resultado | Mensaje |
|---|---|
| Crear / editar / eliminar | "Nota creada / actualizada / eliminada correctamente." |
| 409 duplicado | "Ya existe la nota \"{nombre}\" para este estudiante y profesor." |

### Tabla de decisión
| # | Rol | Nota propia | Acción | Resultado |
|---|---|---|---|---|
| 1 | Administrador | — | Cualquiera | Permitida |
| 2 | Profesor | Sí | Cualquiera | Permitida, sin campo profesor |
| 3 | Profesor | No | Cualquiera | La nota no aparece; el API responde 403 |

### Backend / BD
`POST /api/notas` · `PUT /api/notas/{id}` · `DELETE /api/notas/{id}` (JSON): 201, 200, 204, 400, 401, 403, 404, 409, 500.

### Criterios de Aceptación
```gherkin
@RN-07
Escenario 1: El profesor crea una nota
  Dado que Ana Torres abrió "Nueva nota"
  Cuando guarda "Parcial 1" para "Carlos Ruiz" con 4.00
  Entonces ve "Nota creada correctamente."
  Y la nota queda a nombre de Ana Torres

@RN-03
Escenario 2: Valor fuera de rango
  Dado el formulario de nota
  Cuando guarda el valor 5.50
  Entonces ve "El valor debe estar entre 0.00 y 5.00." y no se envía la solicitud

@RN-06
Escenario 3: Duplicado
  Dado que "Carlos Ruiz" ya tiene "Parcial 1" con Ana Torres
  Cuando guarda otra igual
  Entonces ve "Ya existe la nota \"Parcial 1\" para este estudiante y profesor."

@RN-10
Escenario 4: Eliminar
  Dado la nota "Parcial 1" de "Carlos Ruiz"
  Cuando confirma la eliminación
  Entonces ve "Nota eliminada correctamente." y la fila desaparece
```

### Casos de Error / Borde
- El estudiante fue eliminado mientras el formulario estaba abierto: 400 bajo el campo "Estudiante".
- Escribir texto en el selector sin elegir una opción cuenta como vacío.
- El campo de valor acepta coma o punto decimal y muestra punto.
- Los extremos 0.00 y 5.00 son válidos.

### Notas
8 puntos justificados: reúne cuatro validaciones, dos selectores remotos y permisos por propietario. Dividir crear y editar duplicaría el mismo formulario.

### Calificación Fibonacci
| Factor | 0–3 | Justificación |
|---|---|---|
| Complejidad técnica | 3 | Selectores remotos, reglas y permisos. |
| Incertidumbre | 1 | Supuesto GAP-01. |
| Volumen | 2 | Formulario y tres acciones. |
| Dependencias / riesgo | 3 | Depende de los tres recursos. |
| **Total → Puntos** | 9 → **8** | |

**Veredicto:** Lista con supuestos (GAP-01)
