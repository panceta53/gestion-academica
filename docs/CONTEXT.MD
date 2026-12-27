# CONTEXT — Sistema de gestión académica

| Campo | Valor |
|---|---|
| Versión | 0.5 |
| Fecha | 2026-12-27 |
| Estado | Revisado por el candidato — 2026-12-27 |
| Fuentes | F1: enunciado "Prueba Técnica .NET" (PDF) · F2: audio del evaluador · F3: decisiones del candidato |

## 1. Problema y objetivo

Se requiere una aplicación web que permita administrar estudiantes, profesores y notas mediante una API REST en .NET y un cliente Angular.

El objetivo de la entrega es demostrar criterio de ingeniería: cada requisito del enunciado cumplido, verificado con pruebas y documentado.

## 2. Actores

| Actor | Descripción |
|---|---|
| Administrador | Gestiona estudiantes, profesores, notas y usuarios. |
| Profesor | Consulta estudiantes y profesores; gestiona únicamente sus propias notas. |

## 3. Glosario

| Término | Definición |
|---|---|
| Estudiante | Persona que recibe notas. |
| Profesor | Persona que asigna notas. |
| Nota | Calificación con nombre (por ejemplo, "Parcial 1") y valor, asignada por un profesor a un estudiante. |

## 4. Alcance

**Incluido:** CRUD de los tres recursos, inicio de sesión con roles, administración de usuarios, paginación, búsqueda y ordenamiento en el servidor, alertas de cada acción, panel de promedios, migraciones y script SQL, colección de Postman, Docker Compose, integración continua y documento de instalación con capturas.

**Excluido:** registro público de usuarios, recuperación de contraseña, roles o permisos configurables, multiinstitución, caché distribuida, microservicios y despliegue en la nube.

## 5. Modelo de datos

Los nombres de tablas y columnas del enunciado se respetan literalmente.

| Tabla | Columnas | Restricciones |
|---|---|---|
| Estudiante | id, nombre | PK id |
| Profesor | id, nombre | PK id |
| Nota | id, nombre, idProfesor, idEstudiante, valor | PK id · FK idProfesor → Profesor · FK idEstudiante → Estudiante · CHECK de valor |
| Usuario (adicional) | id, correo, contrasenaHash, rol, idProfesor, activo | PK id · correo único · FK opcional idProfesor → Profesor |

## 6. Requisitos funcionales

| ID | Requisito | Prioridad | Fuente |
|---|---|---|---|
| RF-01 | Crear, consultar, editar y eliminar estudiantes. | Must | F1 |
| RF-02 | Crear, consultar, editar y eliminar profesores. | Must | F1 |
| RF-03 | Crear, consultar, editar y eliminar notas. | Must | F1 |
| RF-04 | Menú de navegación hacia Estudiantes, Profesores y Notas, con una tabla en cada página. | Must | F1 |
| RF-05 | Paginar los listados. | Must | F1, F2 |
| RF-06 | Mostrar una alerta con el resultado de cada creación, edición y eliminación. | Must | F1, F2 |
| RF-07 | Iniciar y cerrar sesión, con permisos según el rol. | Should | F3 |
| RF-08 | Buscar y ordenar los listados. | Should | F3 |
| RF-09 | Mostrar un panel con totales y promedios. | Could | F3 |
| RF-10 | Listar, crear, editar, activar y desactivar usuarios, asignando su rol. | Should | F3 |
| RF-11 | Usar la aplicación desde computador y teléfono; por debajo de 768 px las tablas se muestran como acordeón. | Should | F3 |
| RF-12 | Filtrar los listados con un comportamiento común en todas las tablas. | Should | F3 |

## 7. Reglas de negocio (EARS)

| ID | Regla |
|---|---|
| RN-01 | El sistema deberá exigir un nombre de 3 a 100 caracteres, sin contar espacios al inicio ni al final, en estudiantes y profesores. |
| RN-02 | El sistema deberá exigir un nombre de nota de 3 a 100 caracteres. |
| RN-03 | El sistema deberá aceptar valores de nota entre 0.00 y 5.00, con máximo dos decimales. |
| RN-04 | Si se intenta guardar una nota con un estudiante o profesor inexistente, entonces el sistema deberá rechazar la operación e indicar el campo inválido. |
| RN-05 | Si se intenta eliminar un estudiante o profesor con notas asociadas, entonces el sistema deberá rechazar la eliminación e informar cuántas notas lo impiden. |
| RN-06 | Si ya existe una nota con el mismo nombre para el mismo estudiante y profesor, entonces el sistema deberá rechazar el duplicado. |
| RN-07 | Mientras el usuario tenga rol Profesor, el sistema deberá permitirle crear, editar y eliminar únicamente sus propias notas. |
| RN-08 | Mientras el usuario tenga rol Profesor, el sistema deberá permitirle solo consultar estudiantes y profesores. |
| RN-09 | Si una solicitud no incluye un token válido, entonces el sistema deberá responder 401; si el rol no tiene permiso, deberá responder 403. |
| RN-10 | Cuando el usuario solicite eliminar un registro, el sistema deberá pedir confirmación antes de ejecutar la eliminación. |
| RN-11 | El sistema deberá ofrecer páginas de 10, 25 o 50 registros, con 10 como valor predeterminado. |
| RN-12 | Si se acumulan cinco intentos fallidos de inicio de sesión en un minuto desde el mismo origen, entonces el sistema deberá rechazar nuevos intentos con el estado 429. |
| RN-13 | El sistema deberá exigir un correo con formato válido y único en cada usuario. |
| RN-14 | El sistema deberá exigir contraseñas de 8 a 64 caracteres ASCII, con al menos una letra y un número. |
| RN-15 | Cuando un usuario tenga rol Profesor, el sistema deberá exigir su vínculo con un profesor que no esté vinculado a otro usuario. |
| RN-16 | Si un usuario está desactivado, entonces el sistema deberá rechazar su inicio de sesión y sus solicitudes. |
| RN-17 | Si un administrador intenta desactivarse o quitarse su propio rol, entonces el sistema deberá rechazar la operación. |
| RN-18 | Si se intenta eliminar un profesor vinculado a un usuario, entonces el sistema deberá rechazar la eliminación. |

### Tabla de decisión: permisos

| Operación | Administrador | Profesor (recurso propio) | Profesor (recurso ajeno) | Anónimo |
|---|---|---|---|---|
| Consultar estudiantes y profesores | Sí | Sí | Sí | 401 |
| Modificar estudiantes y profesores | Sí | 403 | 403 | 401 |
| Consultar notas | Sí | Sí | 403 | 401 |
| Modificar notas | Sí | Sí | 403 | 401 |
| Gestionar usuarios | Sí | 403 | 403 | 401 |

## 8. Requisitos no funcionales (ISO/IEC 25010)

| ID | Característica | Escala | Meta | Medición |
|---|---|---|---|---|
| RNF-01 | Eficiencia de desempeño | Percentil 95 de un listado paginado con 10 000 notas, en local | ≤ 300 ms | Prueba de carga corta |
| RNF-02 | Seguridad | Contraseñas almacenadas con BCrypt | Factor de trabajo 12 en el 100 % | Prueba automatizada |
| RNF-03 | Seguridad | Endpoints protegidos, excepto inicio de sesión y salud | 100 % | Prueba automatizada |
| RNF-04 | Mantenibilidad | Cobertura de líneas en dominio y aplicación | ≥ 80 % | Reporte de cobertura en CI |
| RNF-05 | Mantenibilidad | Dependencias que violan Clean Architecture | 0 | Prueba de arquitectura |
| RNF-06 | Portabilidad | Comandos para levantar el sistema desde un clon limpio | 1 (`docker compose up`) | Verificación manual |
| RNF-07 | Usabilidad | Errores de ortografía en la interfaz y la documentación | 0 | Revisión previa a la entrega |

## 9. Decisiones técnicas

| ID | Decisión | Motivo |
|---|---|---|
| ADR-01 | .NET 10 con Clean Architecture e inyección de dependencias nativa. | Última versión con soporte extendido y separación verificable. |
| ADR-02 | EF Core con LINQ sobre PostgreSQL; la paginación se ejecuta en la base de datos. | Evita cargar registros innecesarios en memoria. |
| ADR-03 | Angular 21 con PrimeNG. | Componentes conocidos para tablas, paginación y alertas. |
| ADR-04 | JWT en cookie `HttpOnly`, `Secure` y `SameSite=Strict`; frontend y API bajo el mismo origen mediante proxy; las escrituras exigen la cabecera `X-Requested-With`. Contraseñas con BCrypt. | El código del navegador no puede leer el token y se limita la falsificación de solicitudes (CSRF). |
| ADR-05 | Errores en formato Problem Details (RFC 9457). | Estándar reconocible por cualquier cliente. |
| ADR-06 | Código en inglés; interfaz, mensajes y documentación en español. | Convención de la industria y requisito del evaluador. |
| ADR-07 | Backend y frontend separados (`backend/` y `frontend/`), cada uno con su solución, Dockerfile y pruebas; solo se comunican por el API. | Despliegue y evolución independientes. |
| ADR-08 | Componentes propios y configurables para tabla, formulario, modal y asistente por pasos, construidos desde cero sobre PrimeNG con Atomic Design. | Comportamiento uniforme sin repetir código en cada página. |
| ADR-09 | Tema de PrimeNG con color primario verde. | Identidad visual definida por el candidato. |
| ADR-10 | Recursos y campos del API en español, tal como los nombra el enunciado; código interno en inglés. | El contrato refleja el dominio pedido. |

## 10. Supuestos y vacíos

| ID | Supuesto aplicado | Severidad | Estado |
|---|---|---|---|
| GAP-01 | La escala de notas es de 0.00 a 5.00. | Parametrizable | Por confirmar |
| GAP-02 | No se permite eliminar registros con notas asociadas (sin borrado en cascada). | Parametrizable | Por confirmar |
| GAP-03 | Los usuarios iniciales se crean como datos semilla. | Parametrizable | Por confirmar |
| GAP-04 | La fecha límite de entrega no está definida. | Parametrizable | Abierto |
| GAP-05 | La sesión dura 60 minutos y no se renueva. | Parametrizable | Por confirmar |

## 11. Historias

El listado vigente, sus puntos y la trazabilidad están en `hu/frontend/00-resumen.md`.
