using Domain.Enums;
using Domain.Shared.Validation;

namespace Domain.Entities;

public class Enrollment
{
    private Enrollment()
    {
    }

    public Enrollment(User player, Tournament tournament, DateTime registeredAt)
    {
        Id = Guid.NewGuid();
        Player = player;
        Tournament = tournament;
        RegisteredAt = registeredAt;
        Status = EnrollmentStatus.Accepted;
    }

    public static (Enrollment? Enrollment, Notification Notification) Create(User player, Tournament tournament,
        DateTime registeredAt, bool hasAcceptedEnrollment, int acceptedCount, IReadOnlyList<Skill> declaredSkills)
    {
        return (new Enrollment(player, tournament, registeredAt), new Notification());
    }

    public Guid Id { get; private set; }
    public User Player { get; private set; } = null!;
    public Tournament Tournament { get; private set; } = null!;
    public DateTime RegisteredAt { get; private set; }
    public EnrollmentStatus Status { get; private set; }
}
