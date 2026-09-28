namespace Models;

public class GetSkillsQuery(string? name = null, string? category = null, int? difficulty = null, bool? isActive = null)
{
    public string? Name { get; } = name;

    public string? Category { get; } = category;

    public int? Difficulty { get; } = difficulty;

    public bool? IsActive { get; } = isActive;
}
