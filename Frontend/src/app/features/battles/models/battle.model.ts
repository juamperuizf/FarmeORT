import type { TournamentStatus } from '../../tournaments/models/tournament.model';

export type BattleStatus = 'Pending' | 'Arbitration' | 'Finished' | 'Cancelled';

export const battleStatusLabels: Record<BattleStatus, string> = {
  Pending: 'Pendiente',
  Arbitration: 'En arbitraje',
  Finished: 'Finalizada',
  Cancelled: 'Cancelada',
};

export interface MyBattleResponse {
  id: string;
  tournamentName: string;
  round: number;
  opponentNickname: string;
  status: BattleStatus;
  isMyTurn: boolean;
  tournamentStatus: TournamentStatus;
}

export interface BattleParticipant {
  id: string;
  nickname: string;
  elo: number;
}

export interface SkillLaunch {
  id: string;
  turnNumber: number;
  playerNickname: string;
  skillId: string;
  skillName: string;
  launchedAt: string;
}

export interface BattleResponse {
  id: string;
  round: number;
  playerA: BattleParticipant;
  playerB: BattleParticipant;
  status: BattleStatus;
  currentPlayerNickname: string | null;
  winnerNickname: string | null;
}

export interface BattleFilters {
  status?: BattleStatus;
  round?: number;
  playerId?: string;
}

export interface BattleDetailResponse extends BattleResponse {
  tournamentId: string;
  currentPlayerId: string | null;
  comment: string | null;
  eloChangePlayerA: number | null;
  eloChangePlayerB: number | null;
  launches: SkillLaunch[];
}

export interface LaunchSkillResponse {
  id: string;
  turnNumber: number;
  battleStatus: BattleStatus;
  nextPlayerNickname: string | null;
}

export interface ResolveBattleRequest {
  winnerPlayerId: string;
  comment: string;
}

export interface ResolveBattleResponse {
  status: BattleStatus;
  winnerNickname: string;
  eloChangePlayerA: number;
  eloChangePlayerB: number;
  newEloPlayerA: number;
  newEloPlayerB: number;
}
