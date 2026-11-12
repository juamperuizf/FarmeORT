import { SkillResponse } from '../../skills/models/skill.model';
import type { BattleStatus } from '../../battles/models/battle.model';

export type TournamentStatus = 'Open' | 'InProgress' | 'Suspended' | 'Finished' | 'Cancelled';

export const tournamentStatusLabels: Record<TournamentStatus, string> = {
  Open: 'Abierto',
  InProgress: 'En curso',
  Suspended: 'Suspendido',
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
  eloRuleId: string;
}

export interface BattleSummaryResponse {
  id: string;
  playerANickname: string;
  playerBNickname: string;
  winnerNickname: string | null;
  status: BattleStatus;
}

export interface RoundResponse {
  number: number;
  battles: BattleSummaryResponse[];
}

export interface PlayerSummaryResponse {
  nickname: string;
  elo: number;
}

export interface TournamentDetailResponse extends TournamentResponse {
  requiredSkills: SkillResponse[];
  acceptedPlayers: PlayerSummaryResponse[];
  rounds: RoundResponse[];
  championNickname: string | null;
  suspensionReason: string | null;
}

export interface RoundGenerationResponse {
  roundNumber: number;
}

export type TournamentStatusChange = 'Finished' | 'Cancelled' | 'Suspended' | 'InProgress';

export interface ChangeTournamentStatusRequest {
  status: TournamentStatusChange;
  reason?: string;
}

export interface TournamentQuery {
  name?: string;
  status?: TournamentStatus;
  dateFrom?: string;
  dateTo?: string;
  requiredSkillId?: string;
}

export interface CreateTournamentRequest {
  code: string;
  name: string;
  description: string;
  startDate: string;
  endDate: string;
  capacity: number;
  organizerId: string;
  eloRuleId: string;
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
  eloRuleId: string;
}
