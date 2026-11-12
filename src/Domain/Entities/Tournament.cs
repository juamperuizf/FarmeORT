using Domain.Battles;
using Domain.Enums;
using Domain.Matchmaking;
using Domain.Shared.Validation;

namespace Domain.Entities;

public class Tournament
{
    private const int MinimumCapacity = 4;
    private const int MaximumCapacity = 64;
    private const int MaximumRequiredSkills = 2;
    private const int MinimumSuspensionReasonLength = 10;
    private const int MaximumSuspensionReasonLength = 200;

    private readonly List<Skill> _requiredSkills = [];
    private readonly List<Round> _rounds = [];
    private readonly List<Enrollment> _enrollments = [];

    private Tournament()
    {
    }

    private Tournament(string code, string name, string description,
        DateTime startDate, DateTime endDate, int capacity, User organizer)
    {
        Id = Guid.NewGuid();
        Code = code;
        Name = name;
        Description = description;
        StartDate = startDate;
        EndDate = endDate;
        Capacity = capacity;
        Organizer = organizer;
        Status = TournamentStatus.Open;
    }

    public Guid Id { get; private set; }

    public string Code { get; private set; } = string.Empty;

    public string Name { get; private set; } = string.Empty;

    public string Description { get; private set; } = string.Empty;

    public DateTime StartDate { get; private set; }

    public DateTime EndDate { get; private set; }

    public int Capacity { get; private set; }

    public User Organizer { get; private set; } = null!;

    public TournamentStatus Status { get; private set; }

    public User? Champion { get; private set; }

    public Guid EloRuleId { get; private set; }

    public string? SuspensionReason { get; private set; }

    public IReadOnlyList<Skill> RequiredSkills => _requiredSkills;

    public IReadOnlyList<Round> Rounds => _rounds;

    public IReadOnlyList<Enrollment> Enrollments => _enrollments;

    public bool IsSuspended => Status == TournamentStatus.Suspended;

    public int AcceptedEnrollmentsCount => _enrollments.Count(enrollment => enrollment.Status == EnrollmentStatus.Accepted);

    internal void AddEnrollment(Enrollment enrollment)
    {
        _enrollments.Add(enrollment);
    }

    public (Round? Round, Notification Notification) GenerateRound(IReadOnlyList<User> acceptedPlayers,
        IMatchmakingStrategy matchmakingStrategy, IRandomPlayerSelector randomPlayerSelector)
    {
        var notification = ValidateRoundGeneration(acceptedPlayers);
        if(notification.HasErrors)
        {
            return (null, notification);
        }

        var round = new Round(this, _rounds.Count + 1, matchmakingStrategy.Pair(acceptedPlayers), randomPlayerSelector);
        _rounds.Add(round);
        Status = TournamentStatus.InProgress;
        return (round, notification);
    }

    public Notification ValidateActiveOrganizerCommitment()
    {
        var notification = new Notification();
        if(Status != TournamentStatus.Finished && Status != TournamentStatus.Cancelled)
        {
            notification.AddError($"El usuario es el organizador del torneo '{Name}'.",
                NotificationErrorKind.Conflict);
        }

        return notification;
    }

    public static (Tournament? Tournament, Notification Notification) Create(string code, string name,
        string description, DateTime startDate, DateTime endDate, int capacity, User organizer,
        Guid eloRuleId)
    {
        var notification = new Notification();

        ValidateCode(code, notification);
        ValidateName(name, notification);
        ValidateDescription(description, notification);
        ValidateDates(startDate, endDate, notification);
        ValidateCapacity(capacity, notification);
        ValidateOrganizer(organizer, notification);
        ValidateEloRule(eloRuleId, notification);

        if(notification.HasErrors)
        {
            return (null, notification);
        }

        var tournament = new Tournament(code, name, description, startDate, endDate, capacity, organizer);
        tournament.EloRuleId = eloRuleId;
        return (tournament, notification);
    }

    public Notification AddRequiredSkill(Skill skill, IReadOnlyList<User> playersWithoutSkill)
    {
        var notification = new Notification();

        if(Status != TournamentStatus.Open)
        {
            notification.AddError("Las skills obligatorias solo se pueden modificar mientras el torneo está abierto.",
                NotificationErrorKind.Conflict);
        }

        if(!skill.IsActive)
        {
            notification.AddError("La skill está inactiva y no se puede exigir como obligatoria.", NotificationErrorKind.Conflict);
        }

        if(_requiredSkills.Any(required => required.Id == skill.Id))
        {
            notification.AddError("El torneo ya exige esta skill.", NotificationErrorKind.Conflict);
        }

        foreach(var player in playersWithoutSkill)
        {
            notification.AddError($"El jugador '{player.Nickname}' no tiene la skill declarada.",
                NotificationErrorKind.Conflict);
        }

        if(_requiredSkills.Count >= MaximumRequiredSkills)
        {
            notification.AddError("Un torneo puede tener como máximo 2 skills obligatorias.", NotificationErrorKind.Conflict);
        }

        if(notification.HasErrors)
        {
            return notification;
        }

        _requiredSkills.Add(skill);

        return notification;
    }

    public Notification RemoveRequiredSkill(Guid skillId)
    {
        var notification = new Notification();

        if(Status != TournamentStatus.Open)
        {
            notification.AddError("Las skills obligatorias solo se pueden modificar mientras el torneo está abierto.",
                NotificationErrorKind.Conflict);
            return notification;
        }

        if(_requiredSkills.RemoveAll(required => required.Id == skillId) == 0)
        {
            notification.AddError("La skill no es una skill obligatoria del torneo.", NotificationErrorKind.NotFound);
        }

        return notification;
    }

    public Notification Update(string name, string description, DateTime startDate, DateTime endDate,
        int capacity, User organizer, int acceptedCount, Guid? eloRuleId = null)
    {
        var notification = new Notification();

        ValidateStatus(Status, notification);
        if(notification.HasErrors)
        {
            return notification;
        }

        ValidateName(name, notification);
        ValidateDescription(description, notification);
        ValidateEndDate(startDate, endDate, notification);
        ValidateCapacity(capacity, notification);
        ValidateAcceptedCount(capacity, acceptedCount, notification);
        ValidateOrganizer(organizer, notification);
        ValidateEloRule(eloRuleId, notification);

        if(notification.HasErrors)
        {
            return notification;
        }

        Name = name;
        Description = description;
        StartDate = startDate;
        EndDate = endDate;
        Capacity = capacity;
        Organizer = organizer;
        EloRuleId = eloRuleId ?? EloRuleId;

        return notification;
    }

    public Notification Cancel(IReadOnlyList<Enrollment> acceptedEnrollments)
    {
        var notification = new Notification();

        if(Status != TournamentStatus.Open && Status != TournamentStatus.InProgress
            && Status != TournamentStatus.Suspended)
        {
            notification.AddError("Solo se puede cancelar un torneo abierto, en curso o suspendido.",
                NotificationErrorKind.Conflict);
            return notification;
        }

        Status = TournamentStatus.Cancelled;
        SuspensionReason = null;

        foreach(var enrollment in acceptedEnrollments)
        {
            enrollment.CancelByTournament();
        }

        foreach(var round in _rounds)
        {
            round.CancelUnresolvedBattles();
        }

        return notification;
    }

    public Notification Finish(IReadOnlyList<Enrollment> acceptedEnrollments)
    {
        var notification = new Notification();

        if(Status != TournamentStatus.InProgress)
        {
            notification.AddError("Solo se puede finalizar un torneo en curso.", NotificationErrorKind.Conflict);
            return notification;
        }

        if(HasUnresolvedBattles())
        {
            notification.AddError("Todas las batallas deben estar resueltas antes de finalizar el torneo.",
                NotificationErrorKind.Conflict);
        }

        if(acceptedEnrollments.Count != 1)
        {
            notification.AddError("Debe quedar exactamente un jugador sin eliminar para finalizar el torneo.",
                NotificationErrorKind.Conflict);
        }

        if(notification.HasErrors)
        {
            return notification;
        }

        Champion = acceptedEnrollments[0].Player;
        Status = TournamentStatus.Finished;

        return notification;
    }

    public Notification Suspend(string? reason)
    {
        var notification = new Notification();

        if(Status != TournamentStatus.InProgress)
        {
            notification.AddError("Solo se puede suspender un torneo en curso.", NotificationErrorKind.Conflict);
            return notification;
        }

        var trimmedReason = reason?.Trim();
        ValidateSuspensionReason(trimmedReason, notification);
        if(notification.HasErrors)
        {
            return notification;
        }

        Status = TournamentStatus.Suspended;
        SuspensionReason = trimmedReason;
        return notification;
    }

    public Notification Resume()
    {
        var notification = new Notification();

        if(Status != TournamentStatus.Suspended)
        {
            notification.AddError("Solo se puede reanudar un torneo suspendido.", NotificationErrorKind.Conflict);
            return notification;
        }

        Status = TournamentStatus.InProgress;
        SuspensionReason = null;
        return notification;
    }

    private bool HasUnresolvedBattles()
    {
        return _rounds.SelectMany(round => round.Battles).Any(battle => battle.IsUnresolved);
    }

    private Notification ValidateRoundGeneration(IReadOnlyList<User> acceptedPlayers)
    {
        var notification = new Notification();
        if(Status != TournamentStatus.Open && Status != TournamentStatus.InProgress)
        {
            notification.AddError("Solo se pueden generar rondas en un torneo abierto o en curso.",
                NotificationErrorKind.Conflict);
            return notification;
        }

        if(_rounds.Count == 0 && acceptedPlayers.Count != Capacity)
        {
            notification.AddError("La primera ronda requiere exactamente tantos jugadores aceptados como el cupo del torneo.",
                NotificationErrorKind.Conflict);
            return notification;
        }

        if(HasUnresolvedBattles())
        {
            notification.AddError("Todas las batallas de las rondas anteriores deben estar resueltas antes de generar otra ronda.",
                NotificationErrorKind.Conflict);
            return notification;
        }

        if(acceptedPlayers.Count == 1)
        {
            notification.AddError("Queda un solo jugador aceptado. Finalice el torneo para registrar al campeón.",
                NotificationErrorKind.Conflict);
            return notification;
        }

        if(acceptedPlayers.Count < 2 || acceptedPlayers.Count % 2 != 0)
        {
            notification.AddError("Una ronda requiere una cantidad par de al menos dos jugadores aceptados.",
                NotificationErrorKind.Conflict);
            return notification;
        }

        if(acceptedPlayers.Any(player => player.Role != Role.Player)
            || acceptedPlayers.Select(player => player.Id).Distinct().Count() != acceptedPlayers.Count)
        {
            notification.AddError("Los participantes de una ronda deben ser jugadores distintos.", NotificationErrorKind.Conflict);
            return notification;
        }

        return notification;
    }

    private static void ValidateCode(string value, Notification notification)
    {
        if(string.IsNullOrWhiteSpace(value))
        {
            notification.AddError("El código no puede ser nulo ni vacío.");
            return;
        }

        if(value.Length < 5 || value.Length > 20)
        {
            notification.AddError("El código debe tener entre 5 y 20 caracteres.");
        }

        if(!value.All(char.IsLetterOrDigit))
        {
            notification.AddError("El código debe ser alfanumérico y no puede contener espacios.");
        }
    }

    private static void ValidateName(string value, Notification notification)
    {
        if(string.IsNullOrWhiteSpace(value))
        {
            notification.AddError("El nombre no puede ser nulo ni vacío.");
            return;
        }

        if(value.Length < 5 || value.Length > 60)
        {
            notification.AddError("El nombre debe tener entre 5 y 60 caracteres.");
        }
    }

    private static void ValidateDescription(string value, Notification notification)
    {
        if(string.IsNullOrWhiteSpace(value))
        {
            notification.AddError("La descripción no puede ser nula ni vacía.");
            return;
        }

        if(value.Length < 20 || value.Length > 500)
        {
            notification.AddError("La descripción debe tener entre 20 y 500 caracteres.");
        }
    }

    private static void ValidateDates(DateTime startDate, DateTime endDate, Notification notification)
    {
        if(startDate.Date < DateTime.Now.Date)
        {
            notification.AddError("La fecha de inicio no puede ser anterior a hoy.");
        }

        ValidateEndDate(startDate, endDate, notification);
    }

    private static void ValidateEndDate(DateTime startDate, DateTime endDate, Notification notification)
    {
        if(endDate <= startDate)
        {
            notification.AddError("La fecha de fin debe ser posterior a la fecha de inicio.");
        }
    }

    private static void ValidateCapacity(int value, Notification notification)
    {
        var isPowerOfTwo = value > 0 && (value & (value - 1)) == 0;

        if(!isPowerOfTwo || value < MinimumCapacity || value > MaximumCapacity)
        {
            notification.AddError("El cupo debe ser una potencia de dos entre 4 y 64.");
        }
    }

    private static void ValidateEloRule(Guid? eloRuleId, Notification notification)
    {
        if(eloRuleId == Guid.Empty)
        {
            notification.AddError("La regla de ELO es obligatoria.");
        }
    }

    private static void ValidateSuspensionReason(string? value, Notification notification)
    {
        if(string.IsNullOrWhiteSpace(value))
        {
            notification.AddError("El motivo de la suspensión no puede ser nulo ni vacío.");
            return;
        }

        if(value.Length < MinimumSuspensionReasonLength || value.Length > MaximumSuspensionReasonLength)
        {
            notification.AddError("El motivo de la suspensión debe tener entre 10 y 200 caracteres.");
        }
    }

    private static void ValidateStatus(TournamentStatus status, Notification notification)
    {
        if(status != TournamentStatus.Open)
        {
            notification.AddError("Solo se puede modificar un torneo abierto.", NotificationErrorKind.Conflict);
        }
    }

    private static void ValidateAcceptedCount(int capacity, int acceptedCount, Notification notification)
    {
        if(capacity < acceptedCount)
        {
            notification.AddError("El cupo no puede ser menor que la cantidad de inscripciones aceptadas.",
                NotificationErrorKind.Conflict);
        }
    }

    private static void ValidateOrganizer(User organizer, Notification notification)
    {
        if(organizer.Role != Role.Organizer)
        {
            notification.AddError("El organizador debe tener el rol Organizer.");
        }
    }
}
