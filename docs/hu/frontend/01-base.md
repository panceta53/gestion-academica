# Base compartida

## HU-BASE-01 — Armar la estructura, el tema y la sesión del cliente

| Campo | Valor |
|---|---|
| **Tipo** | [Técnica] |
| **Épica** | Base |
| **Prioridad** | Must |
| **Reglas que hace cumplir** | RN-09 |
| **Dependencias** | Ninguna |
| **Estimación** | 5 pts |

### Narrativa
**Como** sistema, **necesito** una estructura común de navegación y sesión, **para** que cada página se construya sin repetir menú, permisos ni manejo de errores.

### Componentes UI
| Nivel | Pieza | Existe / Nueva | Entradas y salidas | Estado |
|---|---|---|---|---|
| Template | `AppShell` (barra, menú lateral, contenido) | Nueva | `user`, `menuItems` / `logout` | Menú oculto tras un botón bajo 768 px |
| Template | `AuthLayout` | Nueva | — | — |
| Atom | p-toast | PrimeNG | — | Una sola instancia global |
| Core | `authGuard`, `roleGuard` | Nueva | ruta → permitir o redirigir | — |
| Core | `csrfInterceptor`, `errorInterceptor` | Nueva | — | Añade `X-Requested-With`; traduce Problem Details |

Tema: preset de PrimeNG con color primario verde. Contraste mínimo 4.5:1 en textos.

### Lógica / Validaciones
- El token viaja en una cookie `HttpOnly` que el código del cliente no puede leer. El cliente no guarda nada en el almacenamiento del navegador: conserva el usuario en memoria y lo recupera con `GET /api/auth/me`.
- Las opciones que el rol no permite **no existen** en el menú; no se muestran deshabilitadas.
- Una ruta desconocida lleva a `/panel`.

### Backend / BD
N/A. Consume `GET /api/auth/me` (CONTRATOS.yaml v0.2). El frontend llama al API en el mismo origen, a través de un proxy.

### Criterios de Aceptación
```gherkin
@RN-09
Escenario 1: Acceso sin sesión
  Dado que no hay una sesión iniciada
  Cuando se abre "/notas"
  Entonces se muestra la pantalla de inicio de sesión

@RN-09
Escenario 2: Ruta restringida para el profesor
  Dado que Ana Torres inició sesión con rol Profesor
  Cuando abre "/usuarios"
  Entonces llega a "/panel"
  Y el menú no contiene la opción "Usuarios"

@RN-09
Escenario 3: Sesión vencida
  Dado una sesión cuya cookie venció
  Cuando se consulta un listado
  Entonces ve "Su sesión expiró. Ingrese nuevamente." en la pantalla de inicio de sesión
```

### Casos de Error / Borde
- Cookie manipulada: el API responde 401 y se cierra la sesión.
- Varias solicitudes reciben 401 a la vez: se muestra un solo aviso y se redirige una sola vez.
- Recargar la página conserva la sesión y el menú del rol.
- El guard del cliente no es seguridad: el API valida cada solicitud.

### Notas
La cookie `HttpOnly` impide que un XSS robe el token, aunque no que actúe mientras la página esté abierta; por eso se mantiene una política de seguridad de contenido. `SameSite=Strict` y la cabecera `X-Requested-With` limitan el CSRF.

### Calificación Fibonacci
| Factor | 0–3 | Justificación |
|---|---|---|
| Complejidad técnica | 2 | Guards, interceptores y diseño adaptable. |
| Incertidumbre | 0 | Todo definido. |
| Volumen | 3 | Dos plantillas, dos guards y dos interceptores. |
| Dependencias / riesgo | 1 | Contrato de sesión. |
| **Total → Puntos** | 6 → **5** | |

**Veredicto:** Lista

---

## HU-BASE-02 — Construir la tabla genérica responsiva

| Campo | Valor |
|---|---|
| **Tipo** | [Técnica] |
| **Épica** | Base |
| **Prioridad** | Must |
| **Reglas que hace cumplir** | RN-11 |
| **Dependencias** | HU-BASE-01 |
| **Estimación** | 8 pts |

### Narrativa
**Como** sistema, **necesito** una tabla configurable por datos, **para** que los cuatro listados paginen, ordenen y filtren de la misma manera.

### Componentes UI
| Nivel | Pieza | Existe / Nueva | Entradas y salidas | Estado |
|---|---|---|---|---|
| Organism | `DataTable<T>` sobre p-table (lazy) | Nueva | `config: TableConfig<T>`, `page: PagedResult<T>`, `loading`, `error` / `queryChange`, `action`, `retry` | Carga, vacío, sin coincidencias, error |
| Molecule | `SearchInput` | Nueva | `value` / `search` (espera de 300 ms) | — |
| Molecule | `FilterBar` | Nueva | `filters` / `filtersChange`, `clear` | — |

### Lógica / Validaciones
- La tabla **no** pagina ni ordena en memoria: emite `TableQuery { pagina, tamanioPagina, ordenarPor, direccion, busqueda, filtros }`.
- Tamaños de página: 10, 25 y 50; predeterminado 10.
- Cambiar búsqueda, filtro o tamaño regresa a la página 1.
- El estado de la consulta se refleja en los parámetros de la URL.
- Bajo 768 px se muestra un acordeón; cada tarjeta usa el campo de título configurado y ofrece las acciones como botones de ancho completo.
- Una respuesta atrasada nunca reemplaza a una más reciente.

### Backend / BD
N/A. Consume el formato paginado de CONTRATOS.yaml v0.2.

### Criterios de Aceptación
```gherkin
@RN-11
Escenario 1: Paginación en el servidor
  Dado un listado con 128 registros
  Cuando se elige la página 3 con 10 filas
  Entonces se solicita pagina=3 y tamanioPagina=10
  Y el pie muestra "Mostrando 21 a 30 de 128"

@RN-11
Escenario 2: Buscar regresa al inicio
  Dado el listado en la página 3
  Cuando se escribe "Peña" en la búsqueda
  Entonces se solicita la página 1 con busqueda=Peña

@RN-11
Escenario 3: Vista móvil
  Dado una pantalla de 360 px de ancho
  Cuando se abre un listado
  Entonces cada registro aparece como una tarjeta desplegable
  Y no hay desplazamiento horizontal
```

### Casos de Error / Borde
- Al eliminar el único registro de la última página, se muestra la página anterior.
- Parámetros inválidos en la URL (`tamanioPagina=999`) se reemplazan por los predeterminados.
- Un nombre de 100 caracteres se ajusta en varias líneas sin romper el diseño.
- Error de red: aparece "Reintentar" y se conservan los filtros.

### Notas
8 puntos justificados: concentra paginación, orden, filtros, URL y dos presentaciones. Construirla una vez abarata las cuatro páginas siguientes.

### Calificación Fibonacci
| Factor | 0–3 | Justificación |
|---|---|---|
| Complejidad técnica | 3 | Genéricos, sincronización con URL y condiciones de carrera. |
| Incertidumbre | 0 | Todo definido. |
| Volumen | 3 | Un organismo, dos moléculas y vista móvil. |
| Dependencias / riesgo | 2 | La usan cuatro historias. |
| **Total → Puntos** | 8 → **8** | |

**Veredicto:** Lista

---

## HU-BASE-03 — Construir el formulario, el modal y el asistente

| Campo | Valor |
|---|---|
| **Tipo** | [Técnica] |
| **Épica** | Base |
| **Prioridad** | Must |
| **Reglas que hace cumplir** | RN-10 |
| **Dependencias** | HU-BASE-01 |
| **Estimación** | 8 pts |

### Narrativa
**Como** sistema, **necesito** formularios configurables dentro de un modal, **para** que la validación y el envío se comporten igual en toda la aplicación.

### Componentes UI
| Nivel | Pieza | Existe / Nueva | Entradas y salidas | Estado |
|---|---|---|---|---|
| Organism | `DynamicForm` (Reactive Forms tipados) | Nueva | `config: FormConfig`, `value`, `serverErrors` / `submitted` | Errores por campo |
| Organism | `FormDialog` sobre p-dialog | Nueva | `title`, `visible`, `saving` / `confirm`, `cancel` | Pantalla completa bajo 768 px |
| Organism | `StepWizard` sobre p-stepper | Nueva | `steps`, `saving` / `finish`, `cancel` | Paso de revisión al final |
| Molecule | `FormField` | Nueva | `label`, `error`, `required` | — |
| Atom | `LoadingButton` | Nueva | `loading`, `label` | Bloqueado mientras envía |

### Lógica / Validaciones
- El error de un campo aparece al salir de él o al intentar guardar.
- Los errores 400 del servidor se asignan al campo correspondiente.
- Toda eliminación pasa por p-confirmdialog con el nombre del registro.
- El foco entra al primer campo al abrir y vuelve al botón de origen al cerrar.

### Backend / BD
N/A.

### Criterios de Aceptación
```gherkin
@RN-10
Escenario 1: Cancelar una eliminación
  Dado el diálogo "¿Desea eliminar a \"María Peña\"?"
  Cuando se pulsa "Cancelar"
  Entonces no se envía ninguna solicitud
  Y el registro permanece en la tabla

@RN-10
Escenario 2: Envío único
  Dado un formulario válido
  Cuando se pulsa "Guardar" dos veces seguidas
  Entonces se envía una sola solicitud

@RN-10
Escenario 3: El asistente no avanza con errores
  Dado el primer paso con el campo obligatorio vacío
  Cuando se pulsa "Siguiente"
  Entonces permanece en el paso y muestra el mensaje bajo el campo
```

### Casos de Error / Borde
- Cerrar con cambios sin guardar pide confirmación.
- La tecla Escape cierra el diálogo con la misma confirmación.
- "Atrás" en el asistente conserva lo escrito.
- Error 500 al guardar: el diálogo sigue abierto con los datos.

### Notas
8 puntos justificados: son tres organismos que comparten el ciclo de validación y envío.

### Calificación Fibonacci
| Factor | 0–3 | Justificación |
|---|---|---|
| Complejidad técnica | 2 | Formularios tipados dinámicos y manejo de foco. |
| Incertidumbre | 0 | Todo definido. |
| Volumen | 3 | Cinco piezas. |
| Dependencias / riesgo | 3 | Base de todas las escrituras. |
| **Total → Puntos** | 8 → **8** | |

**Veredicto:** Lista
