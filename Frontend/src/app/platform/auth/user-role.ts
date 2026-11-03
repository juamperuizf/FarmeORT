export enum UserRole {
  Player = 'Player',
  Organizer = 'Organizer',
  Administrator = 'Administrator',
}

export const userRoleLabels: Record<UserRole, string> = {
  [UserRole.Player]: 'Jugador',
  [UserRole.Organizer]: 'Organizador',
  [UserRole.Administrator]: 'Administrador',
};
