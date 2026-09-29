namespace Models;

public class PlayerSkillRequest(Guid skillId, int masteryLevel)
{
    public Guid SkillId { get; } = skillId;

    public int MasteryLevel { get; } = masteryLevel;
}
