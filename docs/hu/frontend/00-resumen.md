# Historias de usuario — Frontend

| Campo | Valor |
|---|---|
| Versión | 1.1 |
| Fecha | 2026-12-27 |
| Derivado de | CONTEXT.MD v0.5 · MOCKUPS.MD v1.1 · CONTRATOS.yaml v0.3 |
| Estado | Borrador IA (pendiente de revisión) |

## 1. Resumen ejecutivo

La aplicación permite a un colegio llevar sus estudiantes, profesores y notas. El administrador gestiona toda la información y las cuentas de acceso; cada profesor registra únicamente sus propias notas. Funciona en computador y en teléfono, confirma cada acción con una alerta y explica con palabras claras por qué algo no se pudo hacer.

## 2. Convenciones comunes (aplican a todas las historias)

**Arquitectura:** Angular 21, componentes standalone, `OnPush`, signals, Atomic Design. `shared/` es presentacional (`input()` / `output()`, sin HTTP). Los datos se cargan en la página con `rxResource`. Los textos viven en archivos de constantes.

**Presentación de estados.** Cada historia solo detalla lo que se aparta de esta tabla.

| Estado | Interfaz | Acción posterior |
|---|---|---|
| 200 / 201 / 204 | Alerta verde de la acción | Cierra el diálogo y recarga la tabla |
| 400 | Mensaje de `errors` bajo cada campo | El diálogo sigue abierto y editable |
| 401 | "Su sesión expiró. Ingrese nuevamente." | El interceptor borra la sesión y va a `/iniciar-sesion` |
| 403 | "No tiene permisos para realizar esta acción." | Sin cambios en pantalla |
| 404 | "El registro ya no existe." | Cierra el diálogo y recarga la tabla |
| 409 | Texto de `detail` en alerta roja | Sin cambios en los datos |
| 500 o sin red | "No fue posible completar la operación. Intente de nuevo." | En listados aparece "Reintentar" |

**Definición de terminado:** cada escenario tiene una prueba que lleva su identificador (por ejemplo, `HU-EST-02 · E1`); la pantalla funciona a 360 px y a 1440 px de ancho; se navega con teclado; no hay textos quemados en las plantillas.

## 3. Inventario atómico

| Nivel | Piezas nuevas | Historias que las usan |
|---|---|---|
| Atom | `GradeTag`, `LoadingButton` | NOT, PAN, todos los formularios |
| Molecule | `SearchInput`, `FilterBar`, `FormField`, `StatCard` | Listados, formularios, panel |
| Organism | `DataTable`, `DynamicForm`, `FormDialog`, `StepWizard` | Todas |
| Template | `AppShell`, `AuthLayout` | Todas |
| Page | `Login`, `Dashboard`, `Students`, `Teachers`, `Grades`, `Users` | Una por historia |

## 4. Trazabilidad

| HU | Pantalla | Requisitos | Reglas |
|---|---|---|---|
| HU-BASE-01 | Estructura común | RF-04, RF-06, RF-11 | RN-09 |
| HU-BASE-02 | Tabla genérica | RF-05, RF-08, RF-11, RF-12 | RN-11 |
| HU-BASE-03 | Formulario, modal y asistente | RF-06 | RN-10 |
| HU-AUT-01 | AUT-01 | RF-07 | RN-09, RN-12, RN-16 |
| HU-EST-01 | EST-01 | RF-01, RF-05, RF-08 | RN-08, RN-11 |
| HU-EST-02 | EST-02 | RF-01, RF-06 | RN-01, RN-05, RN-10 |
| HU-PRO-01 | PRO-01 | RF-02, RF-05, RF-08 | RN-08, RN-11 |
| HU-PRO-02 | PRO-01 | RF-02, RF-06 | RN-01, RN-05, RN-18 |
| HU-NOT-01 | NOT-01 | RF-03, RF-05, RF-08, RF-12 | RN-07, RN-11 |
| HU-NOT-02 | NOT-02 | RF-03, RF-06 | RN-02, RN-03, RN-04, RN-06, RN-07, RN-10 |
| HU-USU-01 | USU-01 | RF-10 | RN-16, RN-17 |
| HU-USU-02 | USU-02 | RF-10 | RN-13, RN-14, RN-15, RN-17 |
| HU-PAN-01 | PAN-01 | RF-09 | RN-07 |

## 5. Calificación y orden

| HU | Título | Puntos | Factor dominante | Ambigüedad | Veredicto |
|---|---|---|---|---|---|
| HU-BASE-01 | Estructura, tema y sesión en cliente | 5 | Volumen | Baja | Lista |
| HU-BASE-02 | Tabla genérica responsiva | 8 | Complejidad | Baja | Lista |
| HU-BASE-03 | Formulario, modal y asistente | 8 | Volumen | Baja | Lista |
| HU-AUT-01 | Iniciar sesión | 3 | Integración | Baja | Lista |
| HU-EST-01 | Listar estudiantes | 3 | Integración | Baja | Lista |
| HU-EST-02 | Gestionar estudiantes | 3 | Volumen | Baja | Lista con supuestos (GAP-02) |
| HU-PRO-01 | Listar profesores | 2 | Patrón repetido | Baja | Lista |
| HU-PRO-02 | Gestionar profesores | 2 | Patrón repetido | Baja | Lista con supuestos (GAP-02) |
| HU-NOT-01 | Listar y filtrar notas | 5 | Filtros y rol | Baja | Lista |
| HU-NOT-02 | Gestionar notas | 8 | Reglas y permisos | Baja | Lista con supuestos (GAP-01) |
| HU-USU-01 | Listar y activar usuarios | 3 | Reglas | Baja | Lista |
| HU-USU-02 | Crear y editar usuarios | 5 | Asistente por pasos | Baja | Lista |
| HU-PAN-01 | Ver panel | 3 | Volumen | Baja | Lista |

**Total:** 58 puntos · 13 historias · ninguna de 13 puntos. Las de 8 puntos se justifican en su archivo.

**Olas:** 1) BASE-01 · 2) BASE-02, BASE-03, AUT-01 · 3) EST, PRO · 4) NOT, USU · 5) PAN.

## 6. Glosario adicional

| Término | Definición |
|---|---|
| Alerta | Aviso temporal que informa el resultado de una acción. |
| Asistente | Formulario dividido en pasos con una revisión final. |
| Acordeón | Vista móvil de la tabla: una tarjeta desplegable por fila. |

## 7. Supuestos abiertos

GAP-01 (escala 0.00 a 5.00), GAP-02 (sin borrado en cascada), GAP-03 (usuarios semilla), GAP-04 (fecha de entrega), GAP-05 (sesión de 60 minutos sin renovación).
