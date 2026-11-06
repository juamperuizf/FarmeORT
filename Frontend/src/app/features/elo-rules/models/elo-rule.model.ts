export const standardEloRuleName = 'Estándar';

export interface EloRuleResponse {
  id: string;
  name: string;
  kFactor: number;
}

export interface CreateEloRuleRequest {
  name: string;
  kFactor: number;
}

export type UpdateEloRuleRequest = CreateEloRuleRequest;
