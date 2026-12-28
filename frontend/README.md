# Cliente web — Gestión académica

Aplicación Angular 21 con PrimeNG 21.

## Requisitos

- Node 24.15 o una versión compatible.
- El API en `http://localhost:5281` (perfil `http` de `backend/`).

## Comandos

| Comando                     | Uso                                                                 |
| --------------------------- | ------------------------------------------------------------------- |
| `npm ci`                    | Instalar las dependencias.                                          |
| `npm start`                 | Servir en `http://localhost:4200` con proxy de `/api` hacia el API. |
| `npm test -- --watch=false` | Ejecutar las pruebas.                                               |
| `npm run build`             | Generar la versión de producción en `dist/`.                        |
