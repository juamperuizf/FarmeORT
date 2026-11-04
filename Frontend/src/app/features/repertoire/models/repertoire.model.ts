export interface PlayerSkillResponse {
  skillId: string;
  skillCode: string;
  skillName: string;
  masteryLevel: number;
  declaredAt: string;
}

export interface DeclareSkillRequest {
  skillId: string;
  masteryLevel: number;
}
