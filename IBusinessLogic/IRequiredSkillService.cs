using Domain.Entities;
using Domain.Shared.Validation;
using Models;

namespace IBusinessLogic;

public interface IRequiredSkillService
{
    (IReadOnlyList<Skill>? Skills, Notification Notification) AddRequiredSkill(Guid actorId, Guid tournamentId,
        RequiredSkillRequest request);

    Notification RemoveRequiredSkill(Guid actorId, Guid tournamentId, Guid skillId);

    (IReadOnlyList<Skill>? Skills, Notification Notification) GetRequiredSkills(Guid tournamentId,
        bool isAuthenticated);
}
