using Domain.Entities;
using Domain.Shared.Validation;
using Models;

namespace IBusinessLogic;

public interface ITournamentService
{
    (Tournament? Tournament, Notification Notification) CreateTournament(Guid actorId,
        CreateTournamentRequest request);

    IReadOnlyList<Tournament> GetTournaments(GetTournamentsQuery query, bool isAuthenticated);

    (Tournament? Tournament, Notification Notification) GetTournament(Guid id, bool isAuthenticated);

    (Tournament? Tournament, Notification Notification) UpdateTournament(Guid actorId, Guid id,
        UpdateTournamentRequest request);

    (Tournament? Tournament, Notification Notification) CancelTournament(Guid actorId, Guid id);

    (FinishTournamentResponse? Response, Notification Notification) FinishTournament(Guid actorId, Guid id);

    (Tournament? Tournament, Notification Notification) SuspendTournament(Guid actorId, Guid id, string? reason);

    (Tournament? Tournament, Notification Notification) ResumeTournament(Guid actorId, Guid id);
}
