# Historias de usuario — Backend

| Campo | Valor |
|---|---|
| Versión | 1.0 |
| Fecha | 2026-12-27 |
| Derivado de | CONTEXT.MD v0.5 · HU de frontend v1.1 · CONTRATOS.yaml v0.3 |
| Estado | Borrador IA (pendiente de revisión) |

## 1. Trazabilidad

| HU BE | HU FE atendida | Endpoints | Rama |
|---|---|---|---|
| HU-BE-BASE-01 | HU-BASE-02 | `/health` | feature/HU-BE-BASE-01 |
| HU-BE-BASE-02 | — | — | feature/HU-BE-BASE-02 |
| HU-BE-AUT-01 | HU-AUT-01, HU-BASE-01 | `/api/auth/*` | feature/HU-BE-AUT-01 |
| HU-BE-EST-01 | HU-EST-01, HU-EST-02 | `/api/estudiantes` | feature/HU-BE-EST-01 |
| HU-BE-PRO-01 | HU-PRO-01, HU-PRO-02 | `/api/profesores` | feature/HU-BE-PRO-01 |
| HU-BE-NOT-01 | HU-NOT-01 | `GET /api/notas` | feature/HU-BE-NOT-01 |
| HU-BE-NOT-02 | HU-NOT-02 | Escrituras de `/api/notas` | feature/HU-BE-NOT-02 |
| HU-BE-USU-01 | HU-USU-01, HU-USU-02 | `/api/usuarios` | feature/HU-BE-USU-01 |
| HU-BE-PAN-01 | HU-PAN-01 | `/api/panel` | feature/HU-BE-PAN-01 |
| HU-BE-OPS-01 | Todas | — | feature/HU-BE-OPS-01 |

## 2. Calificación

| HU | Puntos | Veredicto |
|---|---|---|
| HU-BE-BASE-01 | 5 | Lista |
| HU-BE-BASE-02 | 5 | Lista |
| HU-BE-AUT-01 | 8 | Lista |
| HU-BE-EST-01 | 5 | Lista con supuestos (GAP-02) |
| HU-BE-PRO-01 | 3 | Lista con supuestos (GAP-02) |
| HU-BE-NOT-01 | 5 | Lista |
| HU-BE-NOT-02 | 8 | Lista con supuestos (GAP-01) |
| HU-BE-USU-01 | 8 | Lista |
| HU-BE-PAN-01 | 3 | Lista |
| HU-BE-OPS-01 | 5 | Lista con supuestos (GAP-04) |

**Total backend:** 55 puntos en 10 historias. Frontend: 58 puntos en 13 historias.

## 3. Orden de construcción (cortes verticales)

1. HU-BE-BASE-01, HU-BE-BASE-02, HU-BASE-01
2. HU-BE-AUT-01, HU-BASE-02, HU-BASE-03, HU-AUT-01
3. HU-BE-EST-01, HU-EST-01, HU-EST-02 (primer corte completo y demostrable)
4. HU-BE-PRO-01, HU-PRO-01, HU-PRO-02
5. HU-BE-NOT-01, HU-BE-NOT-02, HU-NOT-01, HU-NOT-02
6. HU-BE-USU-01, HU-USU-01, HU-USU-02
7. HU-BE-PAN-01, HU-PAN-01, HU-BE-OPS-01

Si el plazo se acorta, se recortan en este orden: panel, usuarios. Los requisitos del enunciado quedan cubiertos en los pasos 1 a 5.

## 4. Desviaciones del contrato

| Cambio | Motivo | Impacto en el frontend |
|---|---|---|
| `UsuarioSesion` incluye `nombreProfesor` | El encabezado necesita un nombre | Muestra el nombre del profesor o, para el administrador, el correo |
| Toda escritura exige `X-Requested-With` | Protección contra CSRF | Ya contemplado en `csrfInterceptor` |

## 5. Gate de construcción

TDD en cada historia: la prueba derivada del escenario falla primero. Antes de cada commit, revisión del diff.
