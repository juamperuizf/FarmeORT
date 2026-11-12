namespace Models;

public class LaunchSkillRequest(Guid skillId)
{
    public Guid SkillId { get; } = skillId;
}
