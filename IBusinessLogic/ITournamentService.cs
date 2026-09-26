using Domain.Entities;
using Domain.Shared.Validation;
using Models;

namespace IBusinessLogic;

public interface ITournamentService
{
    Task<(Tournament? Tournament, Notification Notification)> CreateTournament(CreateTournamentRequest request);
}
