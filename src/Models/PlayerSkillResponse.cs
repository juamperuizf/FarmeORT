namespace Models;

public class PlayerSkillResponse(Guid skillId, string skillCode, string skillName, int masteryLevel, DateOnly declaredAt)
{
    public Guid SkillId { get; } = skillId;

    public string SkillCode { get; } = skillCode;

    public string SkillName { get; } = skillName;

    public int MasteryLevel { get; } = masteryLevel;

    public DateOnly DeclaredAt { get; } = declaredAt;
}
