using Domain.Entities;

namespace IDataAccess;

public interface ITournamentRepository
{
    bool ExistsByCode(string code);

    void Add(Tournament tournament);

    IReadOnlyList<Tournament> GetAll(TournamentFilter filter);

    Tournament? GetById(Guid id);

    IReadOnlyList<Tournament> GetByOrganizerId(Guid organizerId);

    void Update(Tournament tournament);

    void AddRound(Round round);
}
