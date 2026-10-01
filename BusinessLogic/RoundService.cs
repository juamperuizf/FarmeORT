using Domain.Shared.Validation;
using IBusinessLogic;
using IDataAccess;
using Models;

namespace BusinessLogic;

public class RoundService(ITournamentRepository tournamentRepository) : IRoundService
{
    public (RoundGenerationResponse? Response, Notification Notification) GenerateRound(Guid actorId, Guid tournamentId)
    {
        _ = tournamentRepository.GetById(tournamentId);
        return (null, new Notification());
    }
}
