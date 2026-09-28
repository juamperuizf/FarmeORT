namespace Models;

public class SkillResponse(
    Guid id,
    string code,
    string name,
    string description,
    string category,
    int difficulty,
    bool isActive)
{
    public Guid Id { get; } = id;

    public string Code { get; } = code;

    public string Name { get; } = name;

    public string Description { get; } = description;

    public string Category { get; } = category;

    public int Difficulty { get; } = difficulty;

    public bool IsActive { get; } = isActive;
}
