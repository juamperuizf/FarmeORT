using Domain.Entities;
using Domain.Shared.Validation;
using IBusinessLogic;
using IDataAccess;
using Models;

namespace BusinessLogic;

public class TournamentService(ITournamentRepository tournamentRepository, IUserRepository userRepository)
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

    public Task<IReadOnlyList<Tournament>> GetTournaments(GetTournamentsQuery query, bool isAuthenticated)
    {
        throw new NotImplementedException();
    }

    public Task<(Tournament? Tournament, Notification Notification)> GetTournament(Guid id, bool isAuthenticated)
    {
        throw new NotImplementedException();
    }
}
