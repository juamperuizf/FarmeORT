using Domain.Entities;

namespace IDataAccess;

public interface IBattleRepository
{
    Battle? GetById(Guid id);

    IReadOnlyList<Battle> GetAll(BattleFilter filter);

    IReadOnlyList<Battle> GetByParticipant(Guid playerId, bool myTurn);

    IReadOnlyList<Battle> GetUnresolvedByPlayerId(Guid playerId);

    void AddLaunch(SkillLaunch launch);

    void SaveResolution();
}
