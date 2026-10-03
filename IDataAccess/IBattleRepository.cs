using Domain.Entities;

namespace IDataAccess;

public interface IBattleRepository
{
    Battle? GetById(Guid id);

    IReadOnlyList<Battle> GetAll(BattleFilter filter);

    void AddLaunch(SkillLaunch launch);

    void SaveResolution();
}
