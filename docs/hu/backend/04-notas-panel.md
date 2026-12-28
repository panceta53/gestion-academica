# Notas y panel

## HU-BE-NOT-01 — Consultar notas según el rol

| Campo | Valor |
|---|---|
| **Tipo** | [Usuario] |
| **Épica** | Notas |
| **Prioridad** | Must |
| **Reglas que hace cumplir** | RN-07, RN-11 |
| **Dependencias** | HU-BE-EST-01, HU-BE-PRO-01 |
| **Estimación** | 5 pts |

**Da servicio a:** HU-NOT-01.

### Narrativa
**Yo como** Administrador o Profesor, **quiero** consultar las notas que me corresponden con filtros, **para** revisar el desempeño sin descargar toda la tabla.

### Backend / BD
| Capa | Elemento | Responsabilidad |
|---|---|---|
| Application | `ListGradesQuery`, `GetGradeQuery` | Para Profesor, el filtro por `idProfesor` sale de la sesión (RN-07) |
| Infrastructure | Proyección con `Select` | Nombres de estudiante y profesor en una sola consulta, sin N+1 |
| Api | `GET /api/notas`, `GET /api/notas/{id}` | |

### Matriz de status
| Situación | Status | Mensaje |
|---|---|---|
| Consulta válida | 200 | — |
| Parámetro inválido | 400 | por campo |
| Profesor pide `idProfesor` ajeno o una nota ajena | 403 | "No tiene permisos para realizar esta acción." |
| Nota inexistente | 404 | "El registro ya no existe." |

### Criterios de Aceptación
```gherkin
@RN-07
Escenario 1: Solo las propias
  Dado el profesor 1 con 40 notas y 120 en total
  Cuando consulta GET /api/notas
  Entonces responde 200 con totalRegistros 40

@RN-07
Escenario 2: Nota ajena
  Dado el profesor 1 con sesión
  Cuando consulta una nota del profesor 2
  Entonces responde 403

@RN-11
Escenario 3: Filtros combinados
  Dado 640 notas
  Cuando un administrador filtra idEstudiante=1 y busqueda="Parcial"
  Entonces responde 200 solo con las notas que cumplen ambos criterios

@RN-11 @RN-07
Escenario 4: Rango de valor
  Dado el profesor 1 con sesión
  Cuando consulta GET /api/notas?valorMax=2.99
  Entonces responde 200 solo con sus notas de valor 2.99 o menor

@RN-03
Escenario 5: Rango inválido
  Dado un usuario con sesión
  Cuando consulta GET /api/notas?valorMin=4&valorMax=3
  Entonces responde 400 con el error en el campo valorMin
```

### Casos de Error / Borde
- Filtro por un estudiante inexistente: 200 con lista vacía.
- `valorMin` y `valorMax` son opcionales e incluyentes, de 0.00 a 5.00 con máximo dos decimales y punto decimal. Fuera de eso, o con coma: 400 "El valor debe estar entre 0.00 y 5.00." en ese parámetro.
- `valorMin` mayor que `valorMax`: 400 "El valor mínimo no puede ser mayor que el máximo." en `valorMin`.
- Orden por `estudiante`, `profesor`, `valor`, `nombre` o `id`, siempre con desempate por `id`.
- RNF-01: con 10 000 notas, el percentil 95 del listado es de 300 ms o menos en local.

### Calificación Fibonacci
| Factor | 0–3 | Justificación |
|---|---|---|
| Complejidad técnica | 2 | Alcance por rol y proyección. |
| Incertidumbre | 0 | Todo definido. |
| Volumen | 2 | Dos endpoints. |
| Dependencias / riesgo | 2 | Dos recursos previos. |
| **Total → Puntos** | 6 → **5** | |

**Veredicto:** Lista

---

## HU-BE-NOT-02 — Registrar y corregir notas

| Campo | Valor |
|---|---|
| **Tipo** | [Usuario] |
| **Épica** | Notas |
| **Prioridad** | Must |
| **Reglas que hace cumplir** | RN-02, RN-03, RN-04, RN-06 |
| **Dependencias** | HU-BE-NOT-01 |
| **Estimación** | 8 pts |

**Da servicio a:** HU-NOT-02. La restricción por propietario (RN-07) se define en HU-BE-NOT-01 y aquí se aplica a las escrituras.

### Narrativa
**Yo como** Administrador o Profesor, **quiero** registrar y corregir notas, **para** mantener la calificación vigente de cada estudiante.

### Backend / BD
| Capa | Elemento | Responsabilidad |
|---|---|---|
| Domain | `Grade` | Nombre de 3 a 100; valor `decimal` de 0 a 5 con dos decimales (RN-02, RN-03) |
| Application | Crear, editar y eliminar | Existencia de estudiante y profesor (RN-04); duplicado (RN-06); propietario |
| Infrastructure | Índice único y llaves foráneas | Última línea de defensa ante concurrencia |
| Api | `POST`, `PUT`, `DELETE /api/notas` | |

### Tabla de decisión: `idProfesor`
| # | Rol | `idProfesor` enviado | Nota | Resultado |
|---|---|---|---|---|
| 1 | Administrador | Existente | — | Se usa el enviado |
| 2 | Administrador | Ausente o inexistente | — | 400 en `idProfesor` |
| 3 | Profesor | Ausente o el propio | Propia o nueva | Se usa el de la sesión |
| 4 | Profesor | Ajeno | Cualquiera | 403 |
| 5 | Profesor | Cualquiera | Ajena | 403 |

### Matriz de status
| Situación | Status | Mensaje |
|---|---|---|
| Crear / editar / eliminar | 201 / 200 / 204 | — |
| Valor fuera de rango o con tres decimales | 400 | "El valor debe estar entre 0.00 y 5.00." |
| Estudiante inexistente | 400 | "Seleccione un estudiante." |
| Duplicado | 409 | "Ya existe la nota \"{nombre}\" para este estudiante y profesor." |
| Propietario distinto | 403 | "No tiene permisos para realizar esta acción." |
| Nota inexistente | 404 | "El registro ya no existe." |

### Criterios de Aceptación
```gherkin
@RN-03
Esquema del escenario: Límites del valor
  Dado un administrador con sesión
  Cuando crea una nota con valor <valor>
  Entonces responde <status>
  Ejemplos:
    | valor | status |
    | 0.00  | 201    |
    | 5.00  | 201    |
    | 5.01  | 400    |
    | -0.01 | 400    |
    | 3.999 | 400    |

@RN-06
Escenario 2: Creación simultánea
  Dado que no existe "Parcial 1" para el estudiante 1 con el profesor 1
  Cuando llegan dos solicitudes iguales a la vez
  Entonces una responde 201 y la otra 409
  Y queda un solo registro

@RN-07
Escenario 3: Suplantación
  Dado el profesor 1 con sesión
  Cuando crea una nota con idProfesor 2
  Entonces responde 403 y no se crea

@RN-02 @RN-04
Escenario 4: Nombre corto y estudiante inexistente
  Dado un administrador con sesión
  Cuando crea una nota con nombre "P1" e idEstudiante 9999
  Entonces responde 400 con errores en los campos nombre e idEstudiante
  Y no se crea el registro
```

### Casos de Error / Borde
- Editar conservando el mismo nombre no se considera duplicado de sí misma.
- El nombre se compara recortado y sin distinguir mayúsculas.
- El estudiante eliminado entre la validación y el guardado: la llave foránea se traduce a 400.
- El valor nunca se procesa como `float`.

### Notas
8 puntos justificados: reglas, propietario y concurrencia sobre la misma entidad.

### Calificación Fibonacci
| Factor | 0–3 | Justificación |
|---|---|---|
| Complejidad técnica | 3 | Concurrencia y autorización por propietario. |
| Incertidumbre | 1 | Supuesto GAP-01. |
| Volumen | 2 | Tres endpoints. |
| Dependencias / riesgo | 3 | Cruza los tres recursos. |
| **Total → Puntos** | 9 → **8** | |

**Veredicto:** Lista con supuestos (GAP-01)

---

## HU-BE-PAN-01 — Calcular totales y promedios

| Campo | Valor |
|---|---|
| **Tipo** | [Usuario] |
| **Épica** | Panel |
| **Prioridad** | Could |
| **Reglas que hace cumplir** | RN-07 |
| **Dependencias** | HU-BE-NOT-01 |
| **Estimación** | 3 pts |

**Da servicio a:** HU-PAN-01.

### Narrativa
**Yo como** Administrador o Profesor, **quiero** obtener el resumen calculado, **para** detectar promedios bajos.

### Backend / BD
`GetDashboardQuery` y `GET /api/panel`. Agregaciones con LINQ (`GroupBy`, `Average`, `Take(5)`) ejecutadas en la base. Para Profesor, solo sus notas. Status: 200, 401.

### Criterios de Aceptación
```gherkin
@RN-07
Escenario 1: Promedio del profesor
  Dado el profesor 1 con notas 4.00 y 3.00
  Cuando consulta GET /api/panel
  Entonces responde 200 con promedioGeneral 3.50

@RN-07
Escenario 2: Sin notas
  Dado una base sin notas
  Cuando consulta GET /api/panel
  Entonces responde 200 con promedioGeneral null y listas vacías
```

### Casos de Error / Borde
- Empates de promedio: orden por nombre.
- Promedios redondeados a dos decimales.
- Estudiantes sin notas no aparecen en las listas.

### Calificación Fibonacci
| Factor | 0–3 | Justificación |
|---|---|---|
| Complejidad técnica | 2 | Agregaciones traducibles a SQL. |
| Incertidumbre | 0 | Todo definido. |
| Volumen | 1 | Un endpoint. |
| Dependencias / riesgo | 1 | Notas. |
| **Total → Puntos** | 4 → **3** | |

**Veredicto:** Lista
