export type TournamentStatus = 'Open' | 'InProgress' | 'Finished' | 'Cancelled';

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

export interface UpdateTournamentRequest {
  name: string;
  description: string;
  startDate: string;
  endDate: string;
  capacity: number;
  organizerId: string;
}
