using Domain.Shared.Validation;
using IBusinessLogic;
using IDataAccess;
using Models;

namespace BusinessLogic;

public class RoundService(ITournamentRepository tournamentRepository) : IRoundService
{
    public (RoundGenerationResponse? Response, Notification Notification) GenerateRound(Guid actorId, Guid tournamentId)
    {
        var tournament = tournamentRepository.GetById(tournamentId);
        var notification = new Notification();
        if(tournament is null)
        {
            notification.AddError("Tournament was not found.", NotificationErrorKind.NotFound);
            return (null, notification);
        }

        if(tournament.Organizer.Id != actorId)
        {
            notification.AddError("Only the tournament organizer can generate its rounds.", NotificationErrorKind.Forbidden);
            return (null, notification);
        }

        return (null, notification);
    }
}
