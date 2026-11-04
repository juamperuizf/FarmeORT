export type EnrollmentStatus = 'Accepted' | 'Cancelled' | 'Eliminated';

export const enrollmentStatusLabels: Record<EnrollmentStatus, string> = {
  Accepted: 'Aceptada',
  Cancelled: 'Cancelada',
  Eliminated: 'Eliminada',
};

export interface EnrollmentResponse {
  id: string;
  playerNickname: string;
  playerElo: number;
  tournamentId: string;
  tournamentName: string;
  status: EnrollmentStatus;
  registeredAt: string;
}

export interface EnrollmentQuery {
  tournamentId?: string;
  status?: EnrollmentStatus;
  dateFrom?: string;
  dateTo?: string;
}

export interface ChangeEnrollmentStatusRequest {
  status: 'Cancelled';
}
