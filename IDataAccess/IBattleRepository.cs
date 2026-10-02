using Domain.Entities;

namespace IDataAccess;

public interface IBattleRepository
{
    Battle? GetById(Guid id);

    void AddLaunch(SkillLaunch launch);

    void SaveResolution(Battle battle);
}
