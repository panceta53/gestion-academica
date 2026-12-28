# Acceso y panel

## HU-AUT-01 — Iniciar y cerrar sesión

| Campo | Valor |
|---|---|
| **Tipo** | [Usuario] |
| **Épica** | Acceso |
| **Prioridad** | Should |
| **Reglas que hace cumplir** | RN-09, RN-12, RN-16 |
| **Dependencias** | HU-BASE-01, HU-BASE-03 |
| **Estimación** | 3 pts |

### Narrativa
**Yo como** Administrador o Profesor, **quiero** ingresar con mi correo y contraseña, **para** trabajar solo con la información que mi rol permite.

### Componentes UI
| Nivel | Pieza | Existe / Nueva | Estado |
|---|---|---|---|
| Page | `LoginPage` | Nueva | `loginResource` |
| Template | `AuthLayout` | HU-BASE-01 | — |
| Organism | `DynamicForm` (`LOGIN_FORM`) | HU-BASE-03 | Error general sobre el botón |
| Atom | `LoadingButton` "Ingresar" | HU-BASE-03 | Bloqueado al enviar |

### Lógica / Validaciones
| Campo | Validación | Mensaje |
|---|---|---|
| Correo | Obligatorio, formato de correo | "Ingrese un correo válido." |
| Contraseña | Obligatoria | "Ingrese su contraseña." |

| Estado | Interfaz |
|---|---|
| 401 | "Correo o contraseña incorrectos." (no redirige) |
| 429 | "Demasiados intentos. Espere un minuto e intente de nuevo." |

### Backend / BD
`POST /api/auth/login` (JSON): 200, 400, 401, 429, 500. `POST /api/auth/logout`: 204. El API emite y elimina la cookie de sesión.

### Criterios de Aceptación
```gherkin
@RN-09
Escenario 1: Ingreso correcto
  Dado el usuario activo "admin@colegio.edu.co"
  Cuando ingresa con su contraseña
  Entonces llega a "/panel"
  Y el menú muestra "Usuarios"

@RN-16
Escenario 2: Usuario desactivado
  Dado que "ana@colegio.edu.co" está desactivado
  Cuando intenta ingresar con su contraseña
  Entonces ve "Correo o contraseña incorrectos."

@RN-12
Escenario 3: Demasiados intentos
  Dado cinco intentos fallidos en el último minuto
  Cuando intenta ingresar de nuevo
  Entonces ve "Demasiados intentos. Espere un minuto e intente de nuevo."
```

### Casos de Error / Borde
- La tecla Enter envía el formulario.
- Espacios alrededor del correo se eliminan antes de enviar.
- Con sesión activa, abrir "/iniciar-sesion" lleva al panel.
- "Salir" llama a `POST /api/auth/logout`; el botón Atrás del navegador no muestra datos.
- Si el cierre de sesión falla por red, se informa y la sesión permanece abierta.

### Calificación Fibonacci
| Factor | 0–3 | Justificación |
|---|---|---|
| Complejidad técnica | 1 | Formulario de dos campos y manejo de sesión. |
| Incertidumbre | 0 | Todo definido. |
| Volumen | 1 | Una pantalla. |
| Dependencias / riesgo | 2 | Integración de autenticación. |
| **Total → Puntos** | 4 → **3** | |

**Veredicto:** Lista

---

## HU-PAN-01 — Ver totales y promedios

| Campo | Valor |
|---|---|
| **Tipo** | [Usuario] |
| **Épica** | Panel |
| **Prioridad** | Could |
| **Reglas que hace cumplir** | RN-07 |
| **Dependencias** | HU-BASE-01, HU-NOT-02 |
| **Estimación** | 3 pts |

### Narrativa
**Yo como** Administrador o Profesor, **quiero** ver un resumen académico al ingresar, **para** identificar promedios bajos sin revisar nota por nota.

### Componentes UI
| Nivel | Pieza | Existe / Nueva | Estado |
|---|---|---|---|
| Page | `DashboardPage` | Nueva | `summaryResource` |
| Molecule | `StatCard` | Nueva | Esqueleto de carga |
| Atom | `GradeTag` | Nueva | Verde desde 3.00, rojo por debajo |
| Organism | p-table de 5 filas (mejores y más bajos) | PrimeNG | Vacío |

### Lógica / Validaciones
- El cliente no calcula promedios: los recibe del API.
- Promedios con dos decimales. El color nunca es el único indicador: el valor siempre es visible.
- El rol Profesor no ve la tarjeta del total de profesores; ve las de estudiantes y notas.

### Backend / BD
`GET /api/panel`: 200, 401, 500.

### Criterios de Aceptación
```gherkin
@RN-07
Escenario 1: Resumen del administrador
  Dado 128 estudiantes, 12 profesores y 640 notas
  Cuando abre el panel
  Entonces ve esos tres totales y el promedio general

@RN-07
Escenario 2: Resumen del profesor
  Dado que Ana Torres tiene dos notas, 4.00 y 3.00
  Cuando abre el panel
  Entonces el promedio general es 3.50
  Y no ve el total de profesores

@RN-07
Escenario 3: Sin notas
  Dado que no hay notas registradas
  Cuando abre el panel
  Entonces ve "Aún no hay notas registradas."
```

### Casos de Error / Borde
- Error del API: mensaje con "Reintentar"; el menú sigue disponible.
- Menos de cinco estudiantes con notas: se muestran solo los existentes.
- En móvil las tarjetas se apilan en una columna.

### Calificación Fibonacci
| Factor | 0–3 | Justificación |
|---|---|---|
| Complejidad técnica | 1 | Solo presentación. |
| Incertidumbre | 0 | Todo definido. |
| Volumen | 2 | Una pantalla y dos piezas. |
| Dependencias / riesgo | 1 | Requiere notas. |
| **Total → Puntos** | 4 → **3** | |

**Veredicto:** Lista
