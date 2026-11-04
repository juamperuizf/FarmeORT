export type TournamentStatus = 'Open' | 'InProgress' | 'Finished' | 'Cancelled';

export const tournamentStatusLabels: Record<TournamentStatus, string> = {
  Open: 'Abierto',
  InProgress: 'En curso',
  Finished: 'Finalizado',
  Cancelled: 'Cancelado',
};

export interface TournamentResponse {
  id: string;
  code: string;
  name: string;
  description: string;
  startDate: string;
  endDate: string;
  capacity: number;
  organizerId: string;
  status: TournamentStatus;
  acceptedEnrollments: number;
  organizerName: string;
}

export interface TournamentQuery {
  name?: string;
  status?: TournamentStatus;
}

export interface CreateTournamentRequest {
  code: string;
  name: string;
  description: string;
  startDate: string;
  endDate: string;
  capacity: number;
  organizerId: string;
}

export interface AddRequiredSkillRequest {
  skillId: string;
}

export interface UpdateTournamentRequest {
  name: string;
  description: string;
  startDate: string;
  endDate: string;
  capacity: number;
  organizerId: string;
}
