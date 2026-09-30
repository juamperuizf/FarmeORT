using Domain.Entities;
using Domain.Shared.Validation;
using IBusinessLogic;
using IDataAccess;
using Models;

namespace BusinessLogic;

public class RequiredSkillService(ITournamentRepository tournamentRepository, ISkillRepository skillRepository,
    IEnrollmentRepository enrollmentRepository, ITransactionRunner transactionRunner) : IRequiredSkillService
{
    public Task<(IReadOnlyList<Skill>? Skills, Notification Notification)> AddRequiredSkill(Guid actorId,
        Guid tournamentId, RequiredSkillRequest request)
    {
        return transactionRunner.ExecuteAsync(() => AddRequiredSkillCore(actorId, tournamentId, request));
    }

    private async Task<(IReadOnlyList<Skill>? Skills, Notification Notification)> AddRequiredSkillCore(Guid actorId,
        Guid tournamentId, RequiredSkillRequest request)
    {
        var tournament = await tournamentRepository.GetByIdAsync(tournamentId);
        if(tournament is null)
        {
            return (null, NotFound("Tournament was not found."));
        }

        if(tournament.Organizer.Id != actorId)
        {
            return (null, Forbidden());
        }

        if(request.SkillId == Guid.Empty)
        {
            var invalid = new Notification();
            invalid.AddError("Skill id can't be empty.");
            return (null, invalid);
        }

        var skill = await skillRepository.GetByIdAsync(request.SkillId);
        if(skill is null)
        {
            return (null, NotFound("Skill was not found."));
        }

        var playersWithoutSkill = await enrollmentRepository.GetAcceptedPlayersWithoutSkillAsync(tournamentId,
            request.SkillId);

        var notification = tournament.AddRequiredSkill(skill, playersWithoutSkill);
        if(notification.HasErrors)
        {
            return (null, notification);
        }

        await tournamentRepository.UpdateAsync(tournament);

        return (tournament.RequiredSkills, notification);
    }

    private static Notification Forbidden()
    {
        var notification = new Notification();
        notification.AddError("Only the tournament organizer can manage its required skills.",
            NotificationErrorKind.Forbidden);
        return notification;
    }

    private static Notification NotFound(string message)
    {
        var notification = new Notification();
        notification.AddError(message, NotificationErrorKind.NotFound);
        return notification;
    }

    public Task<Notification> RemoveRequiredSkill(Guid actorId, Guid tournamentId, Guid skillId)
    {
        return transactionRunner.ExecuteAsync(() => RemoveRequiredSkillCore(actorId, tournamentId, skillId));
    }

    private async Task<Notification> RemoveRequiredSkillCore(Guid actorId, Guid tournamentId, Guid skillId)
    {
        var tournament = await tournamentRepository.GetByIdAsync(tournamentId);
        if(tournament is null)
        {
            return NotFound("Tournament was not found.");
        }

        if(tournament.Organizer.Id != actorId)
        {
            return Forbidden();
        }

        var notification = tournament.RemoveRequiredSkill(skillId);
        if(notification.HasErrors)
        {
            return notification;
        }

        await tournamentRepository.UpdateAsync(tournament);

        return notification;
    }

    public async Task<(IReadOnlyList<Skill>? Skills, Notification Notification)> GetRequiredSkills(
        Guid tournamentId, bool isAuthenticated)
    {
        var tournament = await tournamentRepository.GetByIdAsync(tournamentId);

        if(tournament is null || !TournamentVisibility.For(isAuthenticated).Contains(tournament.Status))
        {
            return (null, NotFound("Tournament was not found."));
        }

        return (tournament.RequiredSkills, new Notification());
    }
}
