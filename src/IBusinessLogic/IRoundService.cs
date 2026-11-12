using Domain.Shared.Validation;
using Models;

namespace IBusinessLogic;

public interface IRoundService
{
    (RoundGenerationResponse? Response, Notification Notification) GenerateRound(Guid actorId, Guid tournamentId);
}
