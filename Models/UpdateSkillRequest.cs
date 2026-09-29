namespace Models;

public class UpdateSkillRequest(string name, string description, string category, int difficulty, bool isActive)
{
    public string Name { get; } = name;

    public string Description { get; } = description;

    public string Category { get; } = category;

    public int Difficulty { get; } = difficulty;

    public bool IsActive { get; } = isActive;
}
