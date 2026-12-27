export type Role = 'Administrador' | 'Profesor';

/** `UsuarioSesion` in CONTRATOS.yaml. */
export interface SessionUser {
  id: number;
  correo: string;
  rol: Role;
  idProfesor: number | null;
  nombreProfesor: string | null;
}
