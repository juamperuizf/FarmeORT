using Domain.Entities;
using IDataAccess;

namespace DataAccess.Repositories;

public class SkillRepository(FarmeOrtDbContext context) : ISkillRepository
{
    public bool ExistsByCode(string code)
    {
        var normalizedCode = code.ToUpperInvariant();
        return context.Skills.Any(skill => skill.Code.ToUpper() == normalizedCode);
    }

    public void Add(Skill skill)
    {
        context.Skills.Add(skill);
        context.SaveChanges();
    }

    public IReadOnlyList<Skill> GetAll(SkillFilter filter)
    {
        var skills = context.Skills.AsQueryable();

        if(!string.IsNullOrWhiteSpace(filter.Name))
        {
            var name = filter.Name.ToUpperInvariant();
            skills = skills.Where(skill => skill.Name.ToUpper().Contains(name));
        }

        if(!string.IsNullOrWhiteSpace(filter.Category))
        {
            var category = filter.Category.ToUpperInvariant();
            skills = skills.Where(skill => skill.Category.ToUpper() == category);
        }

        if(filter.Difficulty is not null)
        {
            skills = skills.Where(skill => skill.Difficulty == filter.Difficulty);
        }

        if(filter.IsActive is not null)
        {
            skills = skills.Where(skill => skill.IsActive == filter.IsActive);
        }

        return skills.OrderBy(skill => skill.Code).ToList();
    }

    public Skill? GetById(Guid id)
    {
        return context.Skills.SingleOrDefault(skill => skill.Id == id);
    }

    public void Update(Skill skill)
    {
        context.Skills.Update(skill);
        context.SaveChanges();
    }
}
