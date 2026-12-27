# Usuarios

## HU-USU-01 — Listar y activar usuarios

| Campo | Valor |
|---|---|
| **Tipo** | [Usuario] |
| **Épica** | Usuarios |
| **Prioridad** | Should |
| **Reglas que hace cumplir** | RN-16, RN-17 |
| **Dependencias** | HU-BASE-02, HU-AUT-01 |
| **Estimación** | 3 pts |

### Narrativa
**Yo como** Administrador, **quiero** activar o desactivar cuentas, **para** controlar quién puede ingresar sin borrar su historial.

### Componentes UI
| Nivel | Pieza | Existe / Nueva | Estado |
|---|---|---|---|
| Page | `UsersPage` (`/usuarios`) | Nueva | `usersResource`, `toggleStatus` |
| Organism | `DataTable` (`USERS_TABLE`: Correo, Rol, Profesor, Estado) | HU-BASE-02 | p-tag "Activo" / "Inactivo" |

### Lógica / Validaciones
- La fila del usuario en sesión no tiene la acción de desactivar.
- Desactivar: "¿Desea desactivar a \"{correo}\"? No podrá ingresar." · Activar: "¿Desea activar a \"{correo}\"?"
- Alertas: "Usuario desactivado correctamente." / "Usuario activado correctamente."

### Backend / BD
`GET /api/usuarios` · `PATCH /api/usuarios/{id}/estado` (JSON): 200, 204, 401, 403, 404, 409, 500.

### Criterios de Aceptación
```gherkin
@RN-16
Escenario 1: Desactivar
  Dado el usuario activo "ana@colegio.edu.co"
  Cuando confirma la desactivación
  Entonces ve "Usuario desactivado correctamente." y la etiqueta "Inactivo"

@RN-17
Escenario 2: Cuenta propia
  Dado el administrador "admin@colegio.edu.co" en sesión
  Cuando abre "/usuarios"
  Entonces su fila no ofrece desactivar
```

### Casos de Error / Borde
- Dos pestañas cambian el mismo usuario: la tabla se recarga con el estado vigente.
- El desactivado con sesión abierta vuelve al inicio de sesión en su siguiente solicitud.
- Sin coincidencias de búsqueda: "No se encontraron resultados para la búsqueda."

### Calificación Fibonacci
| Factor | 0–3 | Justificación |
|---|---|---|
| Complejidad técnica | 1 | Una regla de protección propia. |
| Incertidumbre | 0 | Todo definido. |
| Volumen | 1 | Una pantalla. |
| Dependencias / riesgo | 2 | Afecta el acceso. |
| **Total → Puntos** | 4 → **3** | |

**Veredicto:** Lista

---

## HU-USU-02 — Crear y editar usuarios

| Campo | Valor |
|---|---|
| **Tipo** | [Usuario] |
| **Épica** | Usuarios |
| **Prioridad** | Should |
| **Reglas que hace cumplir** | RN-13, RN-14, RN-15, RN-17 |
| **Dependencias** | HU-USU-01, HU-BASE-03, HU-PRO-01 |
| **Estimación** | 5 pts |

### Narrativa
**Yo como** Administrador, **quiero** dar de alta cuentas con su rol, **para** que un profesor nuevo ingrese el mismo día.

### Componentes UI
| Nivel | Pieza | Existe / Nueva | Estado |
|---|---|---|---|
| Organism | `StepWizard` (Cuenta → Rol → Revisión) | HU-BASE-03 | Creación |
| Organism | `FormDialog` + `DynamicForm` (`USER_EDIT_FORM`) | HU-BASE-03 | Edición en un paso |

### Lógica / Validaciones
| Campo | Validación | Mensaje |
|---|---|---|
| Correo | Formato válido | "Ingrese un correo válido." |
| Contraseña | 8 a 64 caracteres ASCII, una letra y un número | "La contraseña debe tener entre 8 y 64 caracteres, con letras y números." |
| Rol | Obligatorio | "Seleccione un rol." |
| Profesor vinculado | Obligatorio si el rol es Profesor | "Seleccione el profesor vinculado." |

- El selector de profesor solo ofrece profesores sin usuario.
- Al editar, una contraseña vacía conserva la actual.
- Al editar la cuenta propia, el rol aparece deshabilitado con la explicación "No puede modificar su propio rol."
- La revisión nunca muestra la contraseña.

### Backend / BD
`POST /api/usuarios` · `GET` y `PUT /api/usuarios/{id}` (JSON): 201, 200, 400, 401, 403, 404, 409, 500.

### Criterios de Aceptación
```gherkin
@RN-15
Escenario 1: Alta de un profesor
  Dado el profesor "Ana Torres" sin usuario
  Cuando finaliza el asistente con "ana@colegio.edu.co" y rol Profesor vinculado a ella
  Entonces ve "Usuario creado correctamente."
  Y la tabla muestra "Ana Torres" en la columna Profesor

@RN-15
Escenario 2: Falta el vínculo
  Dado el paso "Rol" con rol Profesor
  Cuando pulsa "Siguiente" sin elegir profesor
  Entonces ve "Seleccione el profesor vinculado."

@RN-13
Escenario 3: Correo repetido
  Dado que "ana@colegio.edu.co" ya existe
  Cuando finaliza el asistente con ese correo
  Entonces ve "El correo ya está registrado." y conserva los datos escritos

@RN-14
Escenario 4: Contraseña débil
  Dado el paso "Cuenta"
  Cuando escribe "abcdefgh" y pulsa "Siguiente"
  Entonces ve "La contraseña debe tener entre 8 y 64 caracteres, con letras y números."
```

### Casos de Error / Borde
- El correo se compara sin distinguir mayúsculas.
- Cambiar el rol de Profesor a Administrador elimina el vínculo.
- El profesor elegido se vinculó mientras tanto: 409 "El profesor ya está vinculado a otro usuario."
- No hay profesores libres: el selector muestra "No hay profesores disponibles."

### Calificación Fibonacci
| Factor | 0–3 | Justificación |
|---|---|---|
| Complejidad técnica | 2 | Asistente con campos condicionales. |
| Incertidumbre | 0 | Todo definido. |
| Volumen | 2 | Asistente y formulario de edición. |
| Dependencias / riesgo | 2 | Accesos y vínculo con profesor. |
| **Total → Puntos** | 6 → **5** | |

**Veredicto:** Lista
