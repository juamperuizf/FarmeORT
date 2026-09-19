namespace Domain.Entities;

public class Skill
{
    private Skill()
    {
    }

    public Skill(string code, string name, string description, string category, int difficulty)
    {
        Id = Guid.NewGuid();
        Code = code;
        Name = name;
        Description = description;
        Category = category;
        Difficulty = difficulty;
        IsActive = true;
    }

    public Guid Id { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string Category { get; private set; } = string.Empty;
    public int Difficulty { get; private set; }
    public bool IsActive { get; private set; }
}
