using Domain.Entities;
using Domain.Enums;
using Domain.Shared.Validation;
using IBusinessLogic;
using IDataAccess;
using Models;

namespace BusinessLogic;

public class RequiredSkillService(ITournamentRepository tournamentRepository, ISkillRepository skillRepository,
    IEnrollmentRepository enrollmentRepository, IAuditTrail auditTrail) : IRequiredSkillService
{
    public (IReadOnlyList<Skill>? Skills, Notification Notification) AddRequiredSkill(Guid actorId,
        Guid tournamentId, RequiredSkillRequest request)
    {
        var tournament = tournamentRepository.GetById(tournamentId);
        if(tournament is null)
        {
            return (null, NotFound("No se encontró el torneo."));
        }

        if(tournament.Organizer.Id != actorId)
        {
            return (null, Forbidden());
        }

        if(request.SkillId == Guid.Empty)
        {
            var invalid = new Notification();
            invalid.AddError("El id de la skill no puede estar vacío.");
            return (null, invalid);
        }

        var skill = skillRepository.GetById(request.SkillId);
        if(skill is null)
        {
            return (null, NotFound("No se encontró la skill."));
        }

        var playersWithoutSkill = enrollmentRepository.GetAcceptedPlayersWithoutSkill(tournamentId,
            request.SkillId);

        var notification = tournament.AddRequiredSkill(skill, playersWithoutSkill);
        if(notification.HasErrors)
        {
            return (null, notification);
        }

        auditTrail.Record(AuditedEntity.Tournament, tournament.Id, $"Required skill '{skill.Code}' added.", actorId);
        tournamentRepository.Update(tournament);

        return (tournament.RequiredSkills, notification);
    }

    private static Notification Forbidden()
    {
        var notification = new Notification();
        notification.AddError("Solo el organizador del torneo puede gestionar sus skills obligatorias.",
            NotificationErrorKind.Forbidden);
        return notification;
    }

    private static Notification NotFound(string message)
    {
        var notification = new Notification();
        notification.AddError(message, NotificationErrorKind.NotFound);
        return notification;
    }

    public Notification RemoveRequiredSkill(Guid actorId, Guid tournamentId, Guid skillId)
    {
        var tournament = tournamentRepository.GetById(tournamentId);
        if(tournament is null)
        {
            return NotFound("No se encontró el torneo.");
        }

        if(tournament.Organizer.Id != actorId)
        {
            return Forbidden();
        }

        var removed = tournament.RequiredSkills.FirstOrDefault(required => required.Id == skillId);
        var notification = tournament.RemoveRequiredSkill(skillId);
        if(notification.HasErrors)
        {
            return notification;
        }

        auditTrail.Record(AuditedEntity.Tournament, tournament.Id, $"Required skill '{removed!.Code}' removed.",
            actorId);
        tournamentRepository.Update(tournament);

        return notification;
    }

    public (IReadOnlyList<Skill>? Skills, Notification Notification) GetRequiredSkills(
        Guid tournamentId, bool isAuthenticated)
    {
        var tournament = tournamentRepository.GetById(tournamentId);

        if(tournament is null || !TournamentVisibility.For(isAuthenticated).Contains(tournament.Status))
        {
            return (null, NotFound("No se encontró el torneo."));
        }

        return (tournament.RequiredSkills, new Notification());
    }
}
