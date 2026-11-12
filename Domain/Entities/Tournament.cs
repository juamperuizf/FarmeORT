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
            notification.AddError($"The user is the organizer of tournament '{Name}'.",
                NotificationErrorKind.Conflict);
        }

        return notification;
    }

    public static (Tournament? Tournament, Notification Notification) Create(string code, string name,
        string description, DateTime startDate, DateTime endDate, int capacity, User organizer,
        Guid? eloRuleId = null)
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
        tournament.EloRuleId = eloRuleId ?? EloRule.StandardId;
        return (tournament, notification);
    }

    public Notification AddRequiredSkill(Skill skill, IReadOnlyList<User> playersWithoutSkill)
    {
        var notification = new Notification();

        if(Status != TournamentStatus.Open)
        {
            notification.AddError("Required skills can only be modified while the tournament is open.",
                NotificationErrorKind.Conflict);
        }

        if(!skill.IsActive)
        {
            notification.AddError("Skill is inactive and cannot be required.", NotificationErrorKind.Conflict);
        }

        if(_requiredSkills.Any(required => required.Id == skill.Id))
        {
            notification.AddError("Skill is already required by the tournament.", NotificationErrorKind.Conflict);
        }

        foreach(var player in playersWithoutSkill)
        {
            notification.AddError($"Player '{player.Nickname}' does not have the skill declared.",
                NotificationErrorKind.Conflict);
        }

        if(_requiredSkills.Count >= MaximumRequiredSkills)
        {
            notification.AddError("A tournament can have at most 2 required skills.", NotificationErrorKind.Conflict);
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
            notification.AddError("Required skills can only be modified while the tournament is open.",
                NotificationErrorKind.Conflict);
            return notification;
        }

        if(_requiredSkills.RemoveAll(required => required.Id == skillId) == 0)
        {
            notification.AddError("Skill is not a required skill of the tournament.", NotificationErrorKind.NotFound);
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
            notification.AddError("Only an open, in progress or suspended tournament can be cancelled.",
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
            notification.AddError("Only a tournament in progress can be finished.", NotificationErrorKind.Conflict);
            return notification;
        }

        if(HasUnresolvedBattles())
        {
            notification.AddError("All battles must be resolved before finishing the tournament.",
                NotificationErrorKind.Conflict);
        }

        if(acceptedEnrollments.Count != 1)
        {
            notification.AddError("Exactly one non-eliminated player must remain to finish the tournament.",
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
            notification.AddError("Only a tournament in progress can be suspended.", NotificationErrorKind.Conflict);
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
            notification.AddError("Only a suspended tournament can be resumed.", NotificationErrorKind.Conflict);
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
            notification.AddError("Rounds can only be generated for an open or in progress tournament.",
                NotificationErrorKind.Conflict);
            return notification;
        }

        if(_rounds.Count == 0 && acceptedPlayers.Count != Capacity)
        {
            notification.AddError("The first round requires exactly the tournament capacity of accepted players.",
                NotificationErrorKind.Conflict);
            return notification;
        }

        if(HasUnresolvedBattles())
        {
            notification.AddError("All battles from previous rounds must be resolved before generating another round.",
                NotificationErrorKind.Conflict);
            return notification;
        }

        if(acceptedPlayers.Count == 1)
        {
            notification.AddError("Only one accepted player remains. Finish the tournament to register the champion.",
                NotificationErrorKind.Conflict);
            return notification;
        }

        if(acceptedPlayers.Count < 2 || acceptedPlayers.Count % 2 != 0)
        {
            notification.AddError("A round requires an even number of at least two accepted players.",
                NotificationErrorKind.Conflict);
            return notification;
        }

        if(acceptedPlayers.Any(player => player.Role != Role.Player)
            || acceptedPlayers.Select(player => player.Id).Distinct().Count() != acceptedPlayers.Count)
        {
            notification.AddError("Round participants must be distinct players.", NotificationErrorKind.Conflict);
            return notification;
        }

        return notification;
    }

    private static void ValidateCode(string value, Notification notification)
    {
        if(string.IsNullOrWhiteSpace(value))
        {
            notification.AddError("Code can't be null or empty.");
            return;
        }

        if(value.Length < 5 || value.Length > 20)
        {
            notification.AddError("Code needs to be between 5 and 20 characters.");
        }

        if(!value.All(char.IsLetterOrDigit))
        {
            notification.AddError("Code has to be alphanumeric and without spaces.");
        }
    }

    private static void ValidateName(string value, Notification notification)
    {
        if(string.IsNullOrWhiteSpace(value))
        {
            notification.AddError("Name can't be null or empty.");
            return;
        }

        if(value.Length < 5 || value.Length > 60)
        {
            notification.AddError("Name needs to be between 5 and 60 characters.");
        }
    }

    private static void ValidateDescription(string value, Notification notification)
    {
        if(string.IsNullOrWhiteSpace(value))
        {
            notification.AddError("Description can't be null or empty.");
            return;
        }

        if(value.Length < 20 || value.Length > 500)
        {
            notification.AddError("Description needs to be between 20 and 500 characters.");
        }
    }

    private static void ValidateDates(DateTime startDate, DateTime endDate, Notification notification)
    {
        if(startDate.Date < DateTime.Now.Date)
        {
            notification.AddError("Start date can't be earlier than today.");
        }

        ValidateEndDate(startDate, endDate, notification);
    }

    private static void ValidateEndDate(DateTime startDate, DateTime endDate, Notification notification)
    {
        if(endDate <= startDate)
        {
            notification.AddError("End date must be after start date.");
        }
    }

    private static void ValidateCapacity(int value, Notification notification)
    {
        var isPowerOfTwo = value > 0 && (value & (value - 1)) == 0;

        if(!isPowerOfTwo || value < MinimumCapacity || value > MaximumCapacity)
        {
            notification.AddError("Capacity must be a power of two between 4 and 64.");
        }
    }

    private static void ValidateEloRule(Guid? eloRuleId, Notification notification)
    {
        if(eloRuleId == Guid.Empty)
        {
            notification.AddError("Elo rule is required.");
        }
    }

    private static void ValidateSuspensionReason(string? value, Notification notification)
    {
        if(string.IsNullOrWhiteSpace(value))
        {
            notification.AddError("Suspension reason can't be null or empty.");
            return;
        }

        if(value.Length < MinimumSuspensionReasonLength || value.Length > MaximumSuspensionReasonLength)
        {
            notification.AddError("Suspension reason needs to be between 10 and 200 characters.");
        }
    }

    private static void ValidateStatus(TournamentStatus status, Notification notification)
    {
        if(status != TournamentStatus.Open)
        {
            notification.AddError("Only an open tournament can be modified.", NotificationErrorKind.Conflict);
        }
    }

    private static void ValidateAcceptedCount(int capacity, int acceptedCount, Notification notification)
    {
        if(capacity < acceptedCount)
        {
            notification.AddError("Capacity cannot be smaller than the number of accepted enrollments.",
                NotificationErrorKind.Conflict);
        }
    }

    private static void ValidateOrganizer(User organizer, Notification notification)
    {
        if(organizer.Role != Role.Organizer)
        {
            notification.AddError("Organizer must have the Organizer role.");
        }
    }
}
