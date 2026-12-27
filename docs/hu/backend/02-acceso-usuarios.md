# Acceso y usuarios

## HU-BE-AUT-01 — Autenticar con cookie y autorizar por rol

| Campo | Valor |
|---|---|
| **Tipo** | [Usuario] |
| **Épica** | Acceso |
| **Prioridad** | Should |
| **Reglas que hace cumplir** | RN-09, RN-12, RN-16 |
| **Dependencias** | HU-BE-BASE-02 |
| **Estimación** | 8 pts |

**Da servicio a:** HU-AUT-01, HU-BASE-01.

### Narrativa
**Yo como** Administrador o Profesor, **quiero** iniciar una sesión que el código del navegador no pueda leer, **para** que un script malicioso no se lleve mi acceso.

### Backend / BD
| Capa | Elemento | Responsabilidad |
|---|---|---|
| Application | `LoginCommand`, `GetCurrentUserQuery` | Credenciales y usuario activo |
| Application | Puertos `IPasswordHasher`, `ITokenIssuer`, `ICurrentUser` | |
| Infrastructure | BCrypt (factor 12), emisor de JWT | Clave desde configuración, nunca en el repositorio |
| Infrastructure | Contador de intentos fallidos por origen, en memoria | RN-12 |
| Api | `login`, `logout`, `me` | Cookie `sesion`: HttpOnly, Secure, SameSite=Strict, 60 minutos |
| Api | Validación por solicitud | Usuario activo y rol leídos de la base (RN-16) |
| Api | Filtro de `X-Requested-With` | Obligatoria en POST, PUT, PATCH y DELETE |
| Api | Política por defecto | Todo endpoint exige sesión salvo `login`, `logout` y `health` |

### Matriz de status
| Endpoint | Situación | Status | Mensaje |
|---|---|---|---|
| POST /api/auth/login | Credenciales válidas | 200 + cookie | — |
| | Correo inexistente, clave errada o inactivo | 401 | "Correo o contraseña incorrectos." |
| | Campos vacíos | 400 | por campo |
| | Sexto intento fallido en un minuto | 429 | "Demasiados intentos. Espere un minuto e intente de nuevo." |
| GET /api/auth/me | Sin cookie o vencida | 401 | "Sesión no válida." |
| Cualquier escritura | Sin `X-Requested-With` | 403 | "Solicitud no permitida." |

### Criterios de Aceptación
```gherkin
@RN-09
Escenario 1: Cookie protegida
  Dado el usuario activo "admin@colegio.edu.co"
  Cuando inicia sesión
  Entonces responde 200 y la cookie tiene HttpOnly, Secure y SameSite=Strict
  Y el cuerpo no contiene el token

@RN-16
Escenario 2: Desactivación inmediata
  Dado un profesor con una cookie vigente
  Cuando se le desactiva y consulta "GET /api/notas"
  Entonces responde 401

@RN-12
Escenario 3: Fuerza bruta
  Dado cinco intentos fallidos desde un origen
  Cuando llega el sexto en el mismo minuto
  Entonces responde 429 aunque la contraseña sea la correcta

@RN-09
Escenario 4: Escritura sin cabecera
  Dado un administrador con sesión
  Cuando envía "POST /api/estudiantes" sin X-Requested-With
  Entonces responde 403 y no se crea el registro
```

### Casos de Error / Borde
- Un correo inexistente ejecuta igualmente una verificación BCrypt, para que el tiempo de respuesta no revele si existe.
- Detrás del proxy, el origen se toma de las cabeceras reenviadas solo si vienen del proxy de confianza.
- Un JWT con firma alterada o algoritmo `none` responde 401.
- Ni la contraseña ni el token se escriben en los registros.

### Notas
- 8 puntos justificados: cookie, CSRF, límite de intentos y revocación son el núcleo de seguridad y se prueban juntos.
- El contador en memoria no se comparte entre instancias; es suficiente para una sola.
- **Por verificar en la construcción:** envío de la cookie `Secure` desde Postman y Scalar sobre `http://localhost`.

### Calificación Fibonacci
| Factor | 0–3 | Justificación |
|---|---|---|
| Complejidad técnica | 3 | Sesión, CSRF, límite y revocación. |
| Incertidumbre | 0 | Reglas definidas. |
| Volumen | 2 | Tres endpoints y filtros. |
| Dependencias / riesgo | 3 | Seguridad de todo el API. |
| **Total → Puntos** | 8 → **8** | |

**Veredicto:** Lista

---

## HU-BE-USU-01 — Administrar usuarios

| Campo | Valor |
|---|---|
| **Tipo** | [Usuario] |
| **Épica** | Usuarios |
| **Prioridad** | Should |
| **Reglas que hace cumplir** | RN-13, RN-14, RN-15, RN-17 |
| **Dependencias** | HU-BE-AUT-01, HU-BE-PRO-01 |
| **Estimación** | 8 pts |

**Da servicio a:** HU-USU-01, HU-USU-02.

### Narrativa
**Yo como** Administrador, **quiero** gestionar las cuentas, **para** dar o retirar acceso sin intervenir la base de datos.

### Backend / BD
| Capa | Elemento | Responsabilidad |
|---|---|---|
| Domain | `User` | Rol Profesor exige profesor; rol Administrador no lo admite (RN-15) |
| Application | Handlers de listar, consultar, crear, editar y cambiar estado | RN-17 según el usuario en sesión |
| Application | Validadores | RN-13, RN-14 |
| Infrastructure | Índices únicos de `correo` e `idProfesor` | La violación se traduce a 409 |
| Api | `/api/usuarios` | Solo Administrador |

### Matriz de status
| Endpoint | Situación | Status | Mensaje |
|---|---|---|---|
| POST | Datos válidos | 201 | — |
| POST, PUT | Correo repetido | 409 | "El correo ya está registrado." |
| POST, PUT | Profesor ya vinculado | 409 | "El profesor ya está vinculado a otro usuario." |
| POST, PUT | Formato, contraseña o vínculo | 400 | por campo |
| PUT, PATCH | Cambia su propio rol o se desactiva | 409 | "No puede modificar su propio rol ni desactivarse." |
| GET, PUT, PATCH | No existe | 404 | "El registro ya no existe." |
| Todos | Rol Profesor | 403 | "No tiene permisos para realizar esta acción." |

### Criterios de Aceptación
```gherkin
@RN-15
Escenario 1: Alta de profesor
  Dado el profesor 2 sin usuario
  Cuando se envía POST con rol "Profesor" e idProfesor 2
  Entonces responde 201 y la contraseña queda almacenada con BCrypt

@RN-13
Escenario 2: Correo repetido
  Dado "ana@colegio.edu.co" registrado
  Cuando se crea "ANA@colegio.edu.co"
  Entonces responde 409 con "El correo ya está registrado."

@RN-17
Escenario 3: Autodesactivación
  Dado el administrador con id 1 en sesión
  Cuando envía PATCH /api/usuarios/1/estado con activo=false
  Entonces responde 409 y el usuario sigue activo

@RN-14
Escenario 4: Contraseña débil
  Dado los datos de un usuario nuevo
  Cuando la contraseña es "abcdefgh"
  Entonces responde 400 con errors.contrasena
```

### Casos de Error / Borde
- Ninguna respuesta incluye `contrasenaHash`.
- En la edición, una contraseña vacía conserva el hash.
- Dos altas simultáneas con el mismo correo: una recibe 409 por el índice único.
- Contraseña de más de 64 caracteres o con caracteres no ASCII: 400.

### Notas
8 puntos justificados: cinco endpoints sobre una sola entidad con las mismas reglas.

### Calificación Fibonacci
| Factor | 0–3 | Justificación |
|---|---|---|
| Complejidad técnica | 2 | Invariantes y protección de la cuenta propia. |
| Incertidumbre | 0 | Todo definido. |
| Volumen | 3 | Cinco endpoints. |
| Dependencias / riesgo | 3 | Controla el acceso. |
| **Total → Puntos** | 8 → **8** | |

**Veredicto:** Lista
