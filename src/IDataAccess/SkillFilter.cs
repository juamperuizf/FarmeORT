namespace IDataAccess;

public class SkillFilter(string? name, string? category, int? difficulty, bool? isActive)
{
    public string? Name { get; } = name;

    public string? Category { get; } = category;

    public int? Difficulty { get; } = difficulty;

    public bool? IsActive { get; } = isActive;
}
