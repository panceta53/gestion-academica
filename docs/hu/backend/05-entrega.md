# Entrega

## HU-BE-OPS-01 — Empaquetar, verificar y documentar la entrega

| Campo | Valor |
|---|---|
| **Tipo** | [Técnica] |
| **Épica** | Entrega |
| **Prioridad** | Must |
| **Reglas que hace cumplir** | Ninguna (RNF-04 a RNF-07) |
| **Dependencias** | Todas las demás |
| **Estimación** | 5 pts |

### Narrativa
**Como** sistema, **necesito** levantarme y verificarme desde un clon limpio, **para** que el evaluador lo pruebe sin ayuda.

### Alcance
| Entregable | Detalle |
|---|---|
| `docker-compose.yml` | Base de datos, API y frontend; el proxy publica ambos en el mismo origen |
| Integración continua | GitHub Actions: compilación, pruebas, arquitectura y cobertura, con trabajos separados para back y front |
| Postman | Colección y ambiente: inicio de sesión, cabecera `X-Requested-With`, CRUD y casos de error |
| `database/` | `schema.sql` y `seed.sql` |
| `README.md` | Arranque en un comando, credenciales de demostración y decisiones |
| Documento de instalación | Requisitos, pasos y capturas de cada pantalla, incluidas las alertas y la vista móvil |
| ZIP | Código y scripts, sin `bin`, `obj`, `node_modules` ni secretos |

### Criterios de Aceptación
```gherkin
@RNF-06
Escenario 1: Clon limpio
  Dado un equipo con Docker y sin la base creada
  Cuando ejecuta "docker compose up"
  Entonces la aplicación abre en el navegador con datos de ejemplo

@RNF-05
Escenario 2: Dependencia prohibida
  Dado que Domain referencia Infrastructure
  Cuando se ejecutan las pruebas
  Entonces la prueba de arquitectura falla

@RNF-07
Escenario 3: Contenido del ZIP
  Dado el ZIP generado
  Cuando se descomprime en otra carpeta y se sigue el documento
  Entonces la aplicación se levanta sin pasos adicionales
```

### Casos de Error / Borde
- Puerto ocupado: el documento explica cómo cambiarlo.
- Equipo sin Docker: el documento describe el arranque manual con .NET 10, Node y PostgreSQL.
- Se revisa la ortografía de interfaz y documentos antes de empaquetar.

### Calificación Fibonacci
| Factor | 0–3 | Justificación |
|---|---|---|
| Complejidad técnica | 2 | Contenedores, proxy y CI. |
| Incertidumbre | 1 | Fecha de entrega sin definir (GAP-04). |
| Volumen | 3 | Siete entregables. |
| Dependencias / riesgo | 1 | Cierra el proyecto. |
| **Total → Puntos** | 7 → **5** | |

**Veredicto:** Lista con supuestos (GAP-04)
