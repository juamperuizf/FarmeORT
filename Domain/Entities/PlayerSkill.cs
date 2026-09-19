namespace Domain.Entities;

public class PlayerSkill
{
    private PlayerSkill()
    {
    }

    public PlayerSkill(User player, Skill skill, int masteryLevel, DateOnly declaredAt)
    {
        Player = player;
        Skill = skill;
        MasteryLevel = masteryLevel;
        DeclaredAt = declaredAt;
    }

    public User Player { get; private set; } = null!;
    public Skill Skill { get; private set; } = null!;
    public int MasteryLevel { get; private set; }
    public DateOnly DeclaredAt { get; private set; }
}
