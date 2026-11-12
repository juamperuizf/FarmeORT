using Domain.Entities;
using Domain.Enums;
using Domain.Shared.Validation;
using IBusinessLogic;
using IDataAccess;
using Models;

namespace BusinessLogic;

public class TournamentService(ITournamentRepository tournamentRepository, IUserRepository userRepository,
    IEnrollmentRepository enrollmentRepository, IEloRuleRepository eloRuleRepository, IAuditTrail auditTrail)
    : ITournamentService
{
    public (Tournament? Tournament, Notification Notification) CreateTournament(Guid actorId,
        CreateTournamentRequest request)
    {
        var notification = new Notification();

        if(tournamentRepository.ExistsByCode(request.Code))
        {
            notification.AddError("El código ya está registrado.", NotificationErrorKind.Conflict);
        }

        var organizer = userRepository.GetById(request.OrganizerId);
        if(organizer is null)
        {
            notification.AddError("El organizador debe ser un usuario existente.");
            return (null, notification);
        }

        if(request.EloRuleId is null)
        {
            notification.AddError("La regla de ELO es obligatoria.");
            return (null, notification);
        }

        if(eloRuleRepository.GetById(request.EloRuleId.Value) is null)
        {
            notification.AddError("La regla de ELO debe ser una regla existente.");
            return (null, notification);
        }

        var (tournament, domainNotification) = Tournament.Create(request.Code, request.Name,
            request.Description, request.StartDate, request.EndDate, request.Capacity, organizer,
            request.EloRuleId.Value);

        notification.Merge(domainNotification);

        if(notification.HasErrors)
        {
            return (null, notification);
        }

        auditTrail.Record(AuditedEntity.Tournament, tournament!.Id, "Tournament created.", actorId);
        tournamentRepository.Add(tournament);

        return (tournament, notification);
    }

    public IReadOnlyList<Tournament> GetTournaments(GetTournamentsQuery query, bool isAuthenticated)
    {
        var visibleStatuses = TournamentVisibility.For(isAuthenticated);
        TournamentStatus? status = Enum.TryParse<TournamentStatus>(query.Status, out var parsedStatus)
            ? parsedStatus
            : null;
        var filter = new TournamentFilter(visibleStatuses, status, query.DateFrom, query.DateTo, query.Name,
            query.RequiredSkillId);

        return tournamentRepository.GetAll(filter);
    }

    public (Tournament? Tournament, Notification Notification) GetTournament(Guid id,
        bool isAuthenticated)
    {
        var visibleStatuses = TournamentVisibility.For(isAuthenticated);
        var tournament = tournamentRepository.GetById(id);
        var notification = new Notification();

        if(tournament is null || !visibleStatuses.Contains(tournament.Status))
        {
            notification.AddError("No se encontró el torneo.", NotificationErrorKind.NotFound);
            return (null, notification);
        }

        return (tournament, notification);
    }

    public (Tournament? Tournament, Notification Notification) UpdateTournament(Guid actorId, Guid id,
        UpdateTournamentRequest request)
    {
        var tournament = tournamentRepository.GetById(id);

        if(tournament is null)
        {
            var missingNotification = new Notification();
            missingNotification.AddError("No se encontró el torneo.", NotificationErrorKind.NotFound);
            return (null, missingNotification);
        }

        var organizer = userRepository.GetById(request.OrganizerId);

        if(organizer is null)
        {
            var organizerNotification = new Notification();
            organizerNotification.AddError("El organizador debe ser un usuario existente.");
            return (null, organizerNotification);
        }

        if(request.EloRuleId is not null && eloRuleRepository.GetById(request.EloRuleId.Value) is null)
        {
            var ruleNotification = new Notification();
            ruleNotification.AddError("La regla de ELO debe ser una regla existente.");
            return (null, ruleNotification);
        }

        var previousRuleId = tournament.EloRuleId;
        var acceptedCount = enrollmentRepository.CountAccepted(id);
        var notification = tournament.Update(request.Name, request.Description, request.StartDate,
            request.EndDate, request.Capacity, organizer, acceptedCount, request.EloRuleId);

        if(notification.HasErrors)
        {
            return (null, notification);
        }

        var description = previousRuleId == tournament.EloRuleId
            ? "Tournament updated."
            : "Tournament updated and its Elo rule changed.";
        auditTrail.Record(AuditedEntity.Tournament, tournament.Id, description, actorId);
        tournamentRepository.Update(tournament);

        return (tournament, notification);
    }

    public (Tournament? Tournament, Notification Notification) CancelTournament(Guid actorId, Guid id)
    {
        var tournament = tournamentRepository.GetById(id);

        if(tournament is null)
        {
            var missingNotification = new Notification();
            missingNotification.AddError("No se encontró el torneo.", NotificationErrorKind.NotFound);
            return (null, missingNotification);
        }

        var acceptedEnrollments = enrollmentRepository.GetAcceptedByTournamentId(id);
        var notification = tournament.Cancel(acceptedEnrollments);

        if(notification.HasErrors)
        {
            return (null, notification);
        }

        auditTrail.Record(AuditedEntity.Tournament, tournament.Id, "Tournament cancelled.", actorId);
        tournamentRepository.Update(tournament);

        return (tournament, notification);
    }

    public (FinishTournamentResponse? Response, Notification Notification) FinishTournament(Guid actorId, Guid id)
    {
        var tournament = tournamentRepository.GetById(id);

        if(tournament is null)
        {
            var missingNotification = new Notification();
            missingNotification.AddError("No se encontró el torneo.", NotificationErrorKind.NotFound);
            return (null, missingNotification);
        }

        if(tournament.Organizer.Id != actorId)
        {
            var forbiddenNotification = new Notification();
            forbiddenNotification.AddError("Solo el organizador del torneo puede finalizar este torneo.",
                NotificationErrorKind.Forbidden);
            return (null, forbiddenNotification);
        }

        var acceptedEnrollments = enrollmentRepository.GetAcceptedByTournamentId(id);
        var notification = tournament.Finish(acceptedEnrollments);

        if(notification.HasErrors)
        {
            return (null, notification);
        }

        auditTrail.Record(AuditedEntity.Tournament, tournament.Id,
            $"Tournament finished. Champion: {tournament.Champion!.Nickname}.", actorId);
        tournamentRepository.Update(tournament);

        return (new FinishTournamentResponse(tournament.Id, tournament.Status.ToString(), tournament.Champion!.Id,
            tournament.Champion.Nickname), notification);
    }

    public (Tournament? Tournament, Notification Notification) SuspendTournament(Guid actorId, Guid id,
        string? reason)
    {
        return ChangeStatusAsOrganizer(actorId, id, "suspender", tournament => tournament.Suspend(reason),
            tournament => $"Tournament suspended. Reason: {tournament.SuspensionReason}");
    }

    public (Tournament? Tournament, Notification Notification) ResumeTournament(Guid actorId, Guid id)
    {
        return ChangeStatusAsOrganizer(actorId, id, "reanudar", tournament => tournament.Resume(),
            _ => "Tournament resumed.");
    }

    private (Tournament? Tournament, Notification Notification) ChangeStatusAsOrganizer(Guid actorId, Guid id,
        string action, Func<Tournament, Notification> changeStatus, Func<Tournament, string> describe)
    {
        var tournament = tournamentRepository.GetById(id);
        if(tournament is null)
        {
            var missingNotification = new Notification();
            missingNotification.AddError("No se encontró el torneo.", NotificationErrorKind.NotFound);
            return (null, missingNotification);
        }

        if(tournament.Organizer.Id != actorId)
        {
            var forbiddenNotification = new Notification();
            forbiddenNotification.AddError($"Solo el organizador del torneo puede {action} este torneo.",
                NotificationErrorKind.Forbidden);
            return (null, forbiddenNotification);
        }

        var notification = changeStatus(tournament);
        if(notification.HasErrors)
        {
            return (null, notification);
        }

        auditTrail.Record(AuditedEntity.Tournament, tournament.Id, describe(tournament), actorId);

        tournamentRepository.Update(tournament);
        return (tournament, notification);
    }
}
