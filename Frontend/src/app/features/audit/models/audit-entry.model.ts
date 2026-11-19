export type AuditedEntity = 'Tournament' | 'Skill';

export const auditedEntityLabels: Record<AuditedEntity, string> = {
  Tournament: 'Torneo',
  Skill: 'Skill',
};

export interface AuditEntryResponse {
  id: string;
  occurredAt: string;
  entity: AuditedEntity;
  entityId: string;
  description: string;
  userId: string;
  userNickname: string;
}

export interface AuditQuery {
  entity: AuditedEntity;
  entityId: string;
  from: string;
  to: string;
}
