namespace Models;

public class SkillLaunchResponse(int turnNumber, string playerNickname, Guid skillId, string skillName,
    DateTime launchedAt)
{
    public int TurnNumber { get; } = turnNumber;

    public string PlayerNickname { get; } = playerNickname;

    public Guid SkillId { get; } = skillId;

    public string SkillName { get; } = skillName;

    public DateTime LaunchedAt { get; } = launchedAt;
}
