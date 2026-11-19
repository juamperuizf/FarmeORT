using Domain.Shared.Validation;

namespace Domain.Entities;

public class PlayerSkill
{
    private PlayerSkill()
    {
    }

    private PlayerSkill(User player, Skill skill, int masteryLevel, DateOnly declaredAt)
    {
        PlayerId = player.Id;
        SkillId = skill.Id;
        Player = player;
        Skill = skill;
        MasteryLevel = masteryLevel;
        DeclaredAt = declaredAt;
    }

    public Guid PlayerId { get; private set; }
    public Guid SkillId { get; private set; }
    public User Player { get; private set; } = null!;
    public Skill Skill { get; private set; } = null!;
    public int MasteryLevel { get; private set; }
    public DateOnly DeclaredAt { get; private set; }

    public static (PlayerSkill? PlayerSkill, Notification Notification) Create(User player, Skill skill,
        int masteryLevel, DateOnly declaredAt)
    {
        var notification = new Notification();
        if(masteryLevel < 1 || masteryLevel > 5)
        {
            notification.AddError("El nivel de dominio debe estar entre 1 y 5.");
        }

        if(!skill.IsActive)
        {
            notification.AddError("La skill está inactiva y no se puede declarar.", NotificationErrorKind.Conflict);
        }

        if(notification.HasErrors)
        {
            return (null, notification);
        }

        return (new PlayerSkill(player, skill, masteryLevel, declaredAt), notification);
    }
}
