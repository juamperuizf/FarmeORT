using Domain.Entities;
using Domain.Shared.Validation;
using Models;

namespace IBusinessLogic;

public interface IRequiredSkillService
{
    Task<(IReadOnlyList<Skill>? Skills, Notification Notification)> AddRequiredSkill(Guid actorId, Guid tournamentId,
        RequiredSkillRequest request);

    Task<Notification> RemoveRequiredSkill(Guid actorId, Guid tournamentId, Guid skillId);

    Task<(IReadOnlyList<Skill>? Skills, Notification Notification)> GetRequiredSkills(Guid tournamentId,
        bool isAuthenticated);
}
