export interface ImporterParameterResponse {
  name: string;
  label: string;
  type: string;
  isRequired: boolean;
}

export interface ImporterResponse {
  name: string;
  parameters: ImporterParameterResponse[];
}

export interface ImportSkillsRequest {
  values: Record<string, string>;
}

export interface RejectedSkillResponse {
  position: number;
  code: string | null;
  reason: string;
}

export interface ImportSkillsResponse {
  imported: number;
  rejected: RejectedSkillResponse[];
}
