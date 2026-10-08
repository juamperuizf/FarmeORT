using Domain.Enums;
using Domain.Shared.Validation;

namespace Domain.Entities;

public class Enrollment
{
    private Enrollment()
    {
    }

    private Enrollment(User player, Tournament tournament, DateTime registeredAt)
    {
        Id = Guid.NewGuid();
        Player = player;
        Tournament = tournament;
        RegisteredAt = registeredAt;
        Status = EnrollmentStatus.Accepted;
        tournament.AddEnrollment(this);
    }

    public static (Enrollment? Enrollment, Notification Notification) Create(User player, Tournament tournament,
        DateTime registeredAt, bool hasAcceptedEnrollment, int acceptedCount, IReadOnlyList<Skill> declaredSkills)
    {
        var notification = new Notification();
        ValidatePlayer(player, notification);
        ValidateTournamentStatus(tournament, notification);
        ValidateDuplicate(hasAcceptedEnrollment, notification);
        ValidateCapacity(tournament, acceptedCount, notification);
        ValidateRequiredSkills(tournament, declaredSkills, notification);
        return notification.HasErrors
            ? (null, notification)
            : (new Enrollment(player, tournament, registeredAt), notification);
    }

    public Guid Id { get; private set; }
    public User Player { get; private set; } = null!;
    public Tournament Tournament { get; private set; } = null!;
    public DateTime RegisteredAt { get; private set; }
    public EnrollmentStatus Status { get; private set; }

    public Notification Cancel()
    {
        var notification = new Notification();
        ValidateTournamentStatus(Tournament, notification);
        ValidateAcceptedStatus(Status, notification);
        if(!notification.HasErrors)
        {
            Status = EnrollmentStatus.Cancelled;
        }

        return notification;
    }

    public Notification Eliminate()
    {
        var notification = new Notification();
        if(Tournament.Status != TournamentStatus.InProgress || Status != EnrollmentStatus.Accepted)
        {
            notification.AddError("Only an accepted enrollment in a tournament in progress can be eliminated.",
                NotificationErrorKind.Conflict);
            return notification;
        }

        Status = EnrollmentStatus.Eliminated;
        return notification;
    }

    internal void CancelByTournament()
    {
        if(Status == EnrollmentStatus.Accepted)
        {
            Status = EnrollmentStatus.Cancelled;
        }
    }

    public Notification ValidateSkillRemoval(Guid skillId)
    {
        var notification = new Notification();
        if(Status == EnrollmentStatus.Accepted
            && Tournament.Status != TournamentStatus.Finished
            && Tournament.Status != TournamentStatus.Cancelled
            && Tournament.RequiredSkills.Any(skill => skill.Id == skillId))
        {
            notification.AddError($"Skill is required by tournament '{Tournament.Name}' while the enrollment is accepted.",
                NotificationErrorKind.Conflict);
        }

        return notification;
    }

    public Notification ValidateActiveCommitment()
    {
        var notification = new Notification();
        if(Status == EnrollmentStatus.Accepted
            && Tournament.Status != TournamentStatus.Finished
            && Tournament.Status != TournamentStatus.Cancelled)
        {
            notification.AddError($"The user has an accepted enrollment in tournament '{Tournament.Name}'.",
                NotificationErrorKind.Conflict);
        }

        return notification;
    }

    private static void ValidateAcceptedStatus(EnrollmentStatus status, Notification notification)
    {
        if(status != EnrollmentStatus.Accepted)
        {
            notification.AddError("Only an accepted enrollment can be cancelled.", NotificationErrorKind.Conflict);
        }
    }

    private static void ValidatePlayer(User player, Notification notification)
    {
        if(player.Role != Role.Player)
        {
            notification.AddError("Only players can enroll in tournaments.", NotificationErrorKind.Forbidden);
        }
    }

    private static void ValidateTournamentStatus(Tournament tournament, Notification notification)
    {
        if(tournament.Status != TournamentStatus.Open)
        {
            notification.AddError("Enrollments can only be modified while the tournament is open.",
                NotificationErrorKind.Conflict);
        }
    }

    private static void ValidateDuplicate(bool hasAcceptedEnrollment, Notification notification)
    {
        if(hasAcceptedEnrollment)
        {
            notification.AddError("Player already has an accepted enrollment in this tournament.",
                NotificationErrorKind.Conflict);
        }
    }

    private static void ValidateCapacity(Tournament tournament, int acceptedCount, Notification notification)
    {
        if(acceptedCount >= tournament.Capacity)
        {
            notification.AddError("Tournament has reached its capacity.", NotificationErrorKind.Conflict);
        }
    }

    private static void ValidateRequiredSkills(Tournament tournament, IReadOnlyList<Skill> declaredSkills,
        Notification notification)
    {
        foreach(var skill in tournament.RequiredSkills.Where(required =>
                    declaredSkills.All(declared => declared.Id != required.Id)))
        {
            notification.AddError($"Required skill '{skill.Name}' must be declared before enrolling.",
                NotificationErrorKind.Conflict);
        }
    }
}
