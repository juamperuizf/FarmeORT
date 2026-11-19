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
            notification.AddError("Solo se puede eliminar una inscripción aceptada de un torneo en curso.",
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
            notification.AddError($"La skill es obligatoria en el torneo '{Tournament.Name}' mientras la inscripción esté aceptada.",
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
            notification.AddError($"El usuario tiene una inscripción aceptada en el torneo '{Tournament.Name}'.",
                NotificationErrorKind.Conflict);
        }

        return notification;
    }

    private static void ValidateAcceptedStatus(EnrollmentStatus status, Notification notification)
    {
        if(status != EnrollmentStatus.Accepted)
        {
            notification.AddError("Solo se puede cancelar una inscripción aceptada.", NotificationErrorKind.Conflict);
        }
    }

    private static void ValidatePlayer(User player, Notification notification)
    {
        if(player.Role != Role.Player)
        {
            notification.AddError("Solo los jugadores pueden inscribirse en torneos.", NotificationErrorKind.Forbidden);
        }
    }

    private static void ValidateTournamentStatus(Tournament tournament, Notification notification)
    {
        if(tournament.Status != TournamentStatus.Open)
        {
            notification.AddError("Las inscripciones solo se pueden modificar mientras el torneo está abierto.",
                NotificationErrorKind.Conflict);
        }
    }

    private static void ValidateDuplicate(bool hasAcceptedEnrollment, Notification notification)
    {
        if(hasAcceptedEnrollment)
        {
            notification.AddError("El jugador ya tiene una inscripción aceptada en este torneo.",
                NotificationErrorKind.Conflict);
        }
    }

    private static void ValidateCapacity(Tournament tournament, int acceptedCount, Notification notification)
    {
        if(acceptedCount >= tournament.Capacity)
        {
            notification.AddError("El torneo alcanzó su cupo.", NotificationErrorKind.Conflict);
        }
    }

    private static void ValidateRequiredSkills(Tournament tournament, IReadOnlyList<Skill> declaredSkills,
        Notification notification)
    {
        foreach(var skill in tournament.RequiredSkills.Where(required =>
                    declaredSkills.All(declared => declared.Id != required.Id)))
        {
            notification.AddError($"La skill obligatoria '{skill.Name}' debe estar declarada antes de inscribirse.",
                NotificationErrorKind.Conflict);
        }
    }
}
