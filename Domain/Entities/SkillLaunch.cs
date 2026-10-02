namespace Domain.Entities;

public class SkillLaunch
{
    private SkillLaunch()
    {
    }

    internal SkillLaunch(Battle battle, int turnNumber, User player, Skill skill, DateTime launchedAt)
    {
        Id = Guid.NewGuid();
        Battle = battle;
        TurnNumber = turnNumber;
        Player = player;
        Skill = skill;
        LaunchedAt = launchedAt;
    }

    public Guid Id { get; private set; }

    public Battle Battle { get; private set; } = null!;

    public int TurnNumber { get; private set; }

    public User Player { get; private set; } = null!;

    public Skill Skill { get; private set; } = null!;

    public DateTime LaunchedAt { get; private set; }
}
