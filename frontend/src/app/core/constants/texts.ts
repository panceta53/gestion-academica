/** Every user-facing string of the shared structure. */
export const TEXTS = {
  appName: 'Gestión académica',
  signIn: 'Iniciar sesión',
  signOut: 'Salir',
  toggleMenu: 'Abrir o cerrar el menú',
  mainMenu: 'Menú principal',
  skipToContent: 'Saltar al contenido',
  errorTitle: 'Error',
  sessionCheckFailed: 'No fue posible verificar su sesión.',
  retry: 'Reintentar',
  errors: {
    sessionExpired: 'Su sesión expiró. Ingrese nuevamente.',
    forbidden: 'No tiene permisos para realizar esta acción.',
    notFound: 'El registro ya no existe.',
    unexpected: 'No fue posible completar la operación. Intente de nuevo.',
  },
} as const;
