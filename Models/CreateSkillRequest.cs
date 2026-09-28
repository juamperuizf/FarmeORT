namespace Models;

public class CreateSkillRequest(string code, string name, string description, string category, int difficulty)
{
    public string Code { get; } = code;

    public string Name { get; } = name;

    public string Description { get; } = description;

    public string Category { get; } = category;

    public int Difficulty { get; } = difficulty;
}
