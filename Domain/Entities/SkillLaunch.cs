namespace Domain.Entities;

public class SkillLaunch
{
    private SkillLaunch()
    {
    }

    public Guid Id { get; private set; }

    public Battle Battle { get; private set; } = null!;

    public int TurnNumber { get; private set; }

    public User Player { get; private set; } = null!;

    public Skill Skill { get; private set; } = null!;

    public DateTime LaunchedAt { get; private set; }
}
