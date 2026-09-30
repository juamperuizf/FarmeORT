namespace Models;

public class RequiredSkillRequest(Guid skillId)
{
    public Guid SkillId { get; } = skillId;
}
