export interface SkillResponse {
  id: string;
  code: string;
  name: string;
  description: string;
  category: string;
  difficulty: number;
  isActive: boolean;
}

export interface SkillQuery {
  name?: string;
  category?: string;
  difficulty?: number;
  isActive?: boolean;
}

export interface CreateSkillRequest {
  code: string;
  name: string;
  description: string;
  category: string;
  difficulty: number;
}

export interface UpdateSkillRequest {
  name: string;
  description: string;
  category: string;
  difficulty: number;
  isActive: boolean;
}
