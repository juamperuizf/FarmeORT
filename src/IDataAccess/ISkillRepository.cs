using Domain.Entities;

namespace IDataAccess;

public interface ISkillRepository
{
    bool ExistsByCode(string code);

    void Add(Skill skill);

    IReadOnlyList<Skill> GetAll(SkillFilter filter);

    Skill? GetById(Guid id);

    void Update(Skill skill);
}
