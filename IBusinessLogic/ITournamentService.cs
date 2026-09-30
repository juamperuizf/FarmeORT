using Domain.Entities;
using Domain.Shared.Validation;
using Models;

namespace IBusinessLogic;

public interface ITournamentService
{
    Task<(Tournament? Tournament, Notification Notification)> CreateTournament(CreateTournamentRequest request);

    Task<IReadOnlyList<Tournament>> GetTournaments(GetTournamentsQuery query, bool isAuthenticated);

    Task<(Tournament? Tournament, Notification Notification)> GetTournament(Guid id, bool isAuthenticated);

    Task<(Tournament? Tournament, Notification Notification)> UpdateTournament(Guid id,
        UpdateTournamentRequest request);
}
