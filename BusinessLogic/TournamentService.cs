using Domain.Entities;
using Domain.Enums;
using Domain.Shared.Validation;
using IBusinessLogic;
using IDataAccess;
using Models;

namespace BusinessLogic;

public class TournamentService(ITournamentRepository tournamentRepository, IUserRepository userRepository,
    IEnrollmentRepository enrollmentRepository, ITransactionRunner transactionRunner)
    : ITournamentService
{
    public async Task<(Tournament? Tournament, Notification Notification)> CreateTournament(
        CreateTournamentRequest request)
    {
        var notification = new Notification();

        if(await tournamentRepository.ExistsByCodeAsync(request.Code))
        {
            notification.AddError("Code is already registered.", NotificationErrorKind.Conflict);
        }

        var organizer = await userRepository.GetByIdAsync(request.OrganizerId);
        if(organizer is null)
        {
            notification.AddError("Organizer must reference an existing user.");
            return (null, notification);
        }

        var (tournament, domainNotification) = Tournament.Create(request.Code, request.Name,
            request.Description, request.StartDate, request.EndDate, request.Capacity, organizer);

        notification.Merge(domainNotification);

        if(notification.HasErrors)
        {
            return (null, notification);
        }

        await tournamentRepository.AddAsync(tournament!);

        return (tournament, notification);
    }

    public async Task<IReadOnlyList<Tournament>> GetTournaments(GetTournamentsQuery query, bool isAuthenticated)
    {
        var visibleStatuses = TournamentVisibility.For(isAuthenticated);
        TournamentStatus? status = Enum.TryParse<TournamentStatus>(query.Status, out var parsedStatus)
            ? parsedStatus
            : null;
        var filter = new TournamentFilter(visibleStatuses, status, query.DateFrom, query.DateTo, query.Name,
            query.RequiredSkillId);

        return await tournamentRepository.GetAllAsync(filter);
    }

    public async Task<(Tournament? Tournament, Notification Notification)> GetTournament(Guid id,
        bool isAuthenticated)
    {
        var visibleStatuses = TournamentVisibility.For(isAuthenticated);
        var tournament = await tournamentRepository.GetByIdAsync(id);
        var notification = new Notification();

        if(tournament is null || !visibleStatuses.Contains(tournament.Status))
        {
            notification.AddError("Tournament was not found.", NotificationErrorKind.NotFound);
            return (null, notification);
        }

        return (tournament, notification);
    }

    public Task<(Tournament? Tournament, Notification Notification)> UpdateTournament(Guid id,
        UpdateTournamentRequest request)
    {
        return transactionRunner.ExecuteAsync(() => UpdateTournamentCore(id, request));
    }

    private async Task<(Tournament? Tournament, Notification Notification)> UpdateTournamentCore(Guid id,
        UpdateTournamentRequest request)
    {
        var tournament = await tournamentRepository.GetByIdAsync(id);

        if(tournament is null)
        {
            var missingNotification = new Notification();
            missingNotification.AddError("Tournament was not found.", NotificationErrorKind.NotFound);
            return (null, missingNotification);
        }

        var organizer = await userRepository.GetByIdAsync(request.OrganizerId);

        if(organizer is null)
        {
            var organizerNotification = new Notification();
            organizerNotification.AddError("Organizer must reference an existing user.");
            return (null, organizerNotification);
        }

        var acceptedCount = await enrollmentRepository.CountAcceptedAsync(id);
        var notification = tournament.Update(request.Name, request.Description, request.StartDate,
            request.EndDate, request.Capacity, organizer, acceptedCount);

        if(notification.HasErrors)
        {
            return (null, notification);
        }

        await tournamentRepository.UpdateAsync(tournament);

        return (tournament, notification);
    }
}
