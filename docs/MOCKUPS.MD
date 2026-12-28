# MOCKUPS — Sistema de gestión académica

| Versión | Fecha | Derivado de | Stack | Estado |
|---|---|---|---|---|
| 1.1 | 2026-12-27 | CONTEXT.MD v0.3 | Angular 21 + PrimeNG, tema verde | Aprobado |

## 1. Navegación

```
/iniciar-sesion ──> /panel
                     ├── /estudiantes
                     ├── /profesores
                     ├── /notas
                     └── /usuarios     (solo Administrador)
```

## 2. Trazabilidad

| Pantalla | Requisitos | Reglas | Actor |
|---|---|---|---|
| AUT-01 Inicio de sesión | RF-07 | RN-09, RN-12, RN-16 | Todos |
| PAN-01 Panel | RF-04, RF-09 | RN-07 | Todos |
| EST-01 Estudiantes | RF-01, 04, 05, 06, 08 | RN-01, 05, 08, 10, 11 | Todos |
| EST-02 Formulario de estudiante | RF-01, 06 | RN-01 | Administrador |
| PRO-01 Profesores | RF-02, 04, 05, 06, 08 | RN-01, 05, 08, 10, 11, 18 | Todos |
| NOT-01 Notas | RF-03, 04, 05, 06, 08 | RN-07, 10, 11 | Todos |
| NOT-02 Formulario de nota | RF-03, 06 | RN-02, 03, 04, 06, 07 | Todos |
| USU-01 Usuarios | RF-10 | RN-11, 16, 17 | Administrador |
| USU-02 Formulario de usuario | RF-10 | RN-13, 14, 15, 17 | Administrador |

## 3. Comportamiento común

| Respuesta | Lo que ve el usuario |
|---|---|
| 200 / 201 / 204 | Alerta verde con la acción realizada; la tabla se actualiza. |
| 400 | Mensaje bajo cada campo inválido; el diálogo permanece abierto. |
| 401 | Vuelve al inicio de sesión: "Su sesión expiró. Ingrese nuevamente." |
| 403 | Alerta roja: "No tiene permisos para realizar esta acción." |
| 404 | Alerta roja: "El registro ya no existe." y se actualiza la tabla. |
| 409 | Alerta roja con el motivo del conflicto. |
| 429 | "Demasiados intentos. Espere un minuto e intente de nuevo." |
| 500 o sin red | "No fue posible completar la operación. Intente de nuevo." con botón Reintentar en listados. |

Los errores llegan como Problem Details (ADR-05). Mientras hay una solicitud en curso, el botón muestra un indicador y queda bloqueado para evitar envíos dobles.

Estructura común de las páginas internas:

```
+------------------------------------------------------------------------------+
| Gestión académica                      admin@colegio.edu.co (Administrador) [ Salir ] |
+---------------+--------------------------------------------------------------+
| > Panel       |                                                              |
|   Estudiantes |                  contenido de la página                      |
|   Profesores  |                                                              |
|   Notas       |                                                              |
|   Usuarios    |                                                              |
+---------------+--------------------------------------------------------------+
```

### Componentes compartidos

| Componente | Responsabilidad |
|---|---|
| Tabla genérica | Columnas por configuración, paginación y orden en el servidor, filtros, estados de carga, vacío y error, vista móvil. |
| Formulario genérico | Campos y validaciones por configuración. |
| Modal | Apertura de formularios y confirmaciones desde un único servicio. |
| Asistente por pasos | Pasos de formulario y un paso final de revisión. |

### Filtros

Todas las tablas usan la misma barra: búsqueda con espera de 300 ms, selectores propios de cada página y botón "Limpiar filtros". Al filtrar se vuelve a la página 1 y los filtros quedan en la URL.

### Vista móvil (menos de 768 px)

```
+----------------------------------+
| ☰  Gestión académica       [ ⏻ ] |
+----------------------------------+
| Notas              [ + Nueva ]   |
| [ 🔍 Buscar______ ] [ Filtros ]  |
|                                  |
| ▼ Parcial 1 · Carlos Ruiz [4.00] |
|   Profesor: Ana Torres           |
|   [ ✎ Editar                   ] |
|   [ 🗑 Eliminar                ] |
| ▶ Parcial 1 · Pedro Díaz  [2.10] |
|                                  |
|       ‹  1 de 64  ›   [ 10 ▼ ]   |
+----------------------------------+
```

La tabla se convierte en acordeón, los diálogos ocupan toda la pantalla y el menú se abre desde el botón.

---

## AUT-01: Inicio de sesión

```
+------------------------------------------+
|            Gestión académica             |
|                                          |
|  Correo                                  |
|  [admin@colegio.edu.co________________]  |
|  Contraseña                              |
|  [••••••••••••_____________________ 👁]  |
|                                          |
|  (!) Correo o contraseña incorrectos.    |
|                                          |
|              [ Ingresar ]                |
+------------------------------------------+
```

El mismo mensaje se usa para correo inexistente, contraseña errada y usuario desactivado, para no revelar qué cuentas existen.

```gherkin
@RN-09
Escenario: Ingreso correcto
  Dado un usuario activo
  Cuando ingresa su correo y contraseña válidos
  Entonces accede al panel con el menú que corresponde a su rol

@RN-12
Escenario: Demasiados intentos
  Dado que fallaron cinco intentos en un minuto
  Cuando intenta ingresar de nuevo
  Entonces ve "Demasiados intentos. Espere un minuto e intente de nuevo."
```

**PrimeNG:** p-card, pInputText, p-password, p-button, p-message.

## PAN-01: Panel

```
 Panel
 +------------------+  +------------------+  +------------------+
 | Estudiantes      |  | Profesores       |  | Notas            |
 |       128        |  |        12        |  |       640        |
 | [ Ver ]          |  | [ Ver ]          |  | [ Ver ]          |
 +------------------+  +------------------+  +------------------+

 Promedio general: 3.74

 Mejores promedios                     Promedios más bajos
 +----------------------+---------+    +----------------------+---------+
 | Estudiante           | Promedio|    | Estudiante           | Promedio|
 | Carlos Ruiz          |    4.85 |    | Pedro Díaz           |    2.10 |
 +----------------------+---------+    +----------------------+---------+
```

Para el rol Profesor, las notas y promedios se calculan solo con sus notas y no se muestra la tarjeta de Profesores. Sin notas se muestra "Aún no hay notas registradas."

## EST-01: Estudiantes

```
 Estudiantes                                        [ + Nuevo estudiante ]
 [ 🔍 Buscar por nombre______________ ]

 +----------------------------------------------------+--------------------+
 | Nombre ↕                                           | Acciones           |
 +----------------------------------------------------+--------------------+
 | Carlos Ruiz                                        | [ ✎ ]  [ 🗑 ]      |
 | María Peña                                         | [ ✎ ]  [ 🗑 ]      |
 +----------------------------------------------------+--------------------+
 Mostrando 1 a 10 de 128        « ‹  1 2 3 … 13  › »       Filas [ 10 ▼ ]
```

Estado vacío: "No hay estudiantes registrados." · Sin coincidencias: "No se encontraron resultados para la búsqueda."

El rol Profesor no ve el botón de creación ni la columna de acciones.

**Confirmación de eliminación**

```
+-------------------------------------------------+
| Eliminar estudiante                         [x] |
| ¿Desea eliminar a "María Peña"?                 |
| Esta acción no se puede deshacer.               |
|                  [ Cancelar ]  [ Eliminar ]     |
+-------------------------------------------------+
```

```
 (✔) Estudiante eliminado correctamente.
 (✖) No se puede eliminar: el estudiante tiene 4 notas registradas.
```

```gherkin
@RN-05
Escenario: Eliminación bloqueada
  Dado un estudiante con cuatro notas
  Cuando el administrador confirma la eliminación
  Entonces ve el motivo con la cantidad de notas y el estudiante permanece

@RN-11
Escenario: Cambio de tamaño de página
  Dado un listado con 128 estudiantes
  Cuando elige 25 filas
  Entonces ve los primeros 25 de 128 registros
```

**PrimeNG:** p-table (modo lazy), p-paginator integrado, p-iconfield, p-confirmdialog, p-toast.

## EST-02: Formulario de estudiante

```
+-------------------------------------------------+
| Nuevo estudiante                            [x] |
| Nombre *                                        |
| [Ma____________________________________]        |
| (!) El nombre debe tener entre 3 y 100          |
|     caracteres.                                 |
|                  [ Cancelar ]  [ Guardar ]      |
+-------------------------------------------------+
 (✔) Estudiante creado correctamente.
 (✔) Estudiante actualizado correctamente.
```

El título cambia a "Editar estudiante" y el campo se precarga.

```gherkin
@RN-01
Escenario: Nombre demasiado corto
  Dado el formulario de estudiante abierto
  Cuando escribe "Ma" y guarda
  Entonces ve el mensaje de longitud bajo el campo y no se crea el registro
```

**PrimeNG:** p-dialog, pInputText, p-message.

## PRO-01: Profesores

Misma estructura que EST-01 y EST-02, con estos textos:

| Elemento | Texto |
|---|---|
| Botón | "+ Nuevo profesor" |
| Alertas | "Profesor creado / actualizado / eliminado correctamente." |
| Bloqueo por notas | "No se puede eliminar: el profesor tiene {n} notas registradas." |
| Bloqueo por usuario | "No se puede eliminar: el profesor está vinculado a un usuario." |

```gherkin
@RN-18
Escenario: Profesor con usuario vinculado
  Dado un profesor vinculado a un usuario y sin notas
  Cuando el administrador confirma la eliminación
  Entonces ve el motivo y el profesor permanece
```

## NOT-01: Notas

```
 Notas                                                      [ + Nueva nota ]
 [ 🔍 Buscar por nombre ]  [ Estudiante: Todos ▼ ]  [ Profesor: Todos ▼ ]

 +------------+----------------+----------------+---------+------------+
 | Nota ↕     | Estudiante ↕   | Profesor ↕     | Valor ↕ | Acciones   |
 +------------+----------------+----------------+---------+------------+
 | Parcial 1  | Carlos Ruiz    | Ana Torres     |  [4.00] | [ ✎ ][ 🗑 ]|
 | Parcial 1  | Pedro Díaz     | Luis Mora      |  [2.10] | [ ✎ ][ 🗑 ]|
 +------------+----------------+----------------+---------+------------+
 Mostrando 1 a 10 de 640        « ‹  1 2 3 … 64  › »       Filas [ 10 ▼ ]
```

El valor se muestra como etiqueta: verde desde 3.00 y roja por debajo.

El rol Profesor ve solo sus notas; no aparecen la columna ni el filtro de profesor.

**PrimeNG:** p-table, p-select con filtro, p-tag, p-confirmdialog, p-toast.

## NOT-02: Formulario de nota

```
+-------------------------------------------------+
| Nueva nota                                  [x] |
| Nombre de la nota *                             |
| [Parcial 1______________________________]       |
| Estudiante *                                    |
| [ Escriba para buscar…                     ▼ ]  |
| Profesor *              (solo Administrador)    |
| [ Ana Torres                               ▼ ]  |
| Valor (0.00 a 5.00) *                           |
| [ 5.50 ]                                        |
| (!) El valor debe estar entre 0.00 y 5.00.      |
|                  [ Cancelar ]  [ Guardar ]      |
+-------------------------------------------------+
 (✔) Nota creada correctamente.
 (✖) Ya existe la nota "Parcial 1" para este estudiante y profesor.
```

Los selectores buscan en el servidor, porque no conviene cargar todos los registros.

```gherkin
@RN-03
Escenario: Valor fuera de rango
  Dado el formulario de nota abierto
  Cuando escribe 5.50 y guarda
  Entonces ve "El valor debe estar entre 0.00 y 5.00."

@RN-06
Escenario: Nota duplicada
  Dado que Carlos Ruiz ya tiene "Parcial 1" con Ana Torres
  Cuando se intenta crear otra igual
  Entonces ve el mensaje de duplicado y no se crea

@RN-07
Escenario: Profesor crea una nota
  Dado que Ana Torres inició sesión
  Cuando crea una nota
  Entonces queda asignada a Ana Torres sin que deba elegir profesor
```

**PrimeNG:** p-dialog, p-autocomplete, p-inputnumber.

## USU-01: Usuarios

```
 Usuarios                                                 [ + Nuevo usuario ]
 [ 🔍 Buscar por correo______________ ]

 +-----------------------+---------------+-------------+----------+---------+
 | Correo ↕              | Rol ↕         | Profesor    | Estado   | Acciones|
 +-----------------------+---------------+-------------+----------+---------+
 | admin@colegio.edu.co  | Administrador | —           | [Activo] | [ ✎ ]   |
 | ana@colegio.edu.co    | Profesor      | Ana Torres  | [Activo] | [ ✎ ][⏻]|
 +-----------------------+---------------+-------------+----------+---------+
 Mostrando 1 a 2 de 2            « ‹  1  › »               Filas [ 10 ▼ ]
```

El usuario en sesión no muestra la opción de desactivarse. Desactivar y activar piden confirmación.

```gherkin
@RN-16
Escenario: Usuario desactivado
  Dado un profesor con sesión abierta
  Cuando el administrador desactiva su usuario
  Entonces su siguiente solicitud lo devuelve al inicio de sesión
```

## USU-02: Formulario de usuario

La creación usa el asistente por pasos:

```
+-------------------------------------------------+
| Nuevo usuario                               [x] |
|  (1) Cuenta ---- (2) Rol ---- (3) Revisión      |
| Correo *                                        |
| [ana@colegio.edu.co_____________________]       |
| Contraseña *                                    |
| [••••••••___________________________ 👁]        |
| Mínimo 8 caracteres, con letras y números.      |
|                  [ Cancelar ]  [ Siguiente ]    |
+-------------------------------------------------+

+-------------------------------------------------+
|  (✔) Cuenta ---- (2) Rol ---- (3) Revisión      |
| Rol *                                           |
| [ Profesor                                 ▼ ]  |
| Profesor vinculado *      (solo si rol Profesor)|
| [ Ana Torres                               ▼ ]  |
|                  [ Atrás ]     [ Siguiente ]    |
+-------------------------------------------------+

+-------------------------------------------------+
|  (✔) Cuenta ---- (✔) Rol ---- (3) Revisión      |
| Correo:   ana@colegio.edu.co                    |
| Rol:      Profesor                              |
| Profesor: Ana Torres                            |
|                  [ Atrás ]     [ Guardar ]      |
+-------------------------------------------------+
 (✔) Usuario creado correctamente.
 (✖) El correo ya está registrado.
```

Al editar se usa un formulario de un solo paso y la contraseña es opcional: si queda vacía, no cambia.

```gherkin
@RN-15
Escenario: Profesor sin vínculo
  Dado el formulario de usuario con rol Profesor
  Cuando guarda sin elegir un profesor
  Entonces ve "Seleccione el profesor vinculado." y no se crea

@RN-17
Escenario: Autodesactivación
  Dado un administrador con sesión abierta
  Cuando intenta quitarse su propio rol
  Entonces ve "No puede modificar su propio rol ni desactivarse." y no hay cambios
```

## 4. Registro de aprobación

| Pantalla | Estado | Observaciones | Fecha |
|---|---|---|---|
| Todas | Aprobado | Sin observaciones | 2026-12-27 |
