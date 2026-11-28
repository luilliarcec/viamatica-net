import { RoleCode } from '../app/core/models/api.model';
import { LoginResponse } from '../app/core/models/auth.model';

const ROLE_NAMES: Record<RoleCode, string> = {
  ADMIN: 'Administrador',
  GESTOR: 'Gestor',
  CAJERO: 'Cajero',
};

/** Respuesta de login de prueba con el rol indicado y vigente por una hora. */
export function loginResponse(role: RoleCode, expiresInMs = 60 * 60 * 1000): LoginResponse {
  return {
    accessToken: `token-${role.toLowerCase()}`,
    expiresAt: new Date(Date.now() + expiresInMs).toISOString(),
    user: {
      id: 7,
      username: `${role.toLowerCase()}0001`,
      firstName: 'Ana',
      lastName: 'Pérez',
      email: 'ana@example.com',
      role: { id: 1, code: role, name: ROLE_NAMES[role] },
    },
  };
}
