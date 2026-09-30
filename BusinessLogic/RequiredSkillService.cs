using Domain.Entities;
using Domain.Shared.Validation;
using IBusinessLogic;
using IDataAccess;
using Models;

namespace BusinessLogic;

public class RequiredSkillService(ITournamentRepository tournamentRepository, ISkillRepository skillRepository,
    IEnrollmentRepository enrollmentRepository) : IRequiredSkillService
{
    public async Task<(IReadOnlyList<Skill>? Skills, Notification Notification)> AddRequiredSkill(Guid actorId,
        Guid tournamentId, RequiredSkillRequest request)
    {
        var tournament = await tournamentRepository.GetByIdAsync(tournamentId);
        var skill = await skillRepository.GetByIdAsync(request.SkillId);
        var playersWithoutSkill = await enrollmentRepository.GetAcceptedPlayersWithoutSkillAsync(tournamentId,
            request.SkillId);

        var notification = tournament!.AddRequiredSkill(skill!, playersWithoutSkill);
        await tournamentRepository.UpdateAsync(tournament);

        return (tournament.RequiredSkills, notification);
    }

    public Task<Notification> RemoveRequiredSkill(Guid actorId, Guid tournamentId, Guid skillId)
    {
        throw new NotImplementedException();
    }

    public Task<(IReadOnlyList<Skill>? Skills, Notification Notification)> GetRequiredSkills(Guid tournamentId,
        bool isAuthenticated)
    {
        throw new NotImplementedException();
    }
}
