using Domain.Battles;
using Domain.Enums;
using Domain.Shared.Validation;

namespace Domain.Entities;

public class Battle
{
    private const string SuspendedTournamentMessage = "Battles of a suspended tournament cannot be played.";

    private readonly List<SkillLaunch> _launches = [];

    private Battle()
    {
    }

    internal Battle(Round round, User playerA, User playerB, IRandomPlayerSelector randomPlayerSelector)
    {
        Id = Guid.NewGuid();
        Round = round;
        PlayerA = playerA;
        PlayerB = playerB;
        StartingPlayer = SelectStartingPlayer(playerA, playerB, randomPlayerSelector);
        CurrentPlayer = StartingPlayer;
        Status = BattleStatus.Pending;
    }

    public Guid Id { get; private set; }

    public Round Round { get; private set; } = null!;

    public User PlayerA { get; private set; } = null!;

    public User PlayerB { get; private set; } = null!;

    public User StartingPlayer { get; private set; } = null!;

    public User? CurrentPlayer { get; private set; }

    public BattleStatus Status { get; private set; }

    public User? Winner { get; private set; }

    public string? Comment { get; private set; }

    public int? EloChangePlayerA { get; private set; }

    public int? EloChangePlayerB { get; private set; }

    public IReadOnlyList<SkillLaunch> Launches => _launches;

    public bool IsUnresolved => Status == BattleStatus.Pending || Status == BattleStatus.Arbitration;

    public Notification Resolve(Guid winnerPlayerId, string? comment, int eloChangePlayerA, int eloChangePlayerB)
    {
        var notification = ValidateResolution(winnerPlayerId, comment);
        if(notification.HasErrors)
        {
            return notification;
        }

        Winner = winnerPlayerId == PlayerA.Id ? PlayerA : PlayerB;
        Comment = comment!.Trim();
        EloChangePlayerA = eloChangePlayerA;
        EloChangePlayerB = eloChangePlayerB;
        Status = BattleStatus.Finished;
        CurrentPlayer = null;
        return notification;
    }

    public Notification ValidateResolution(Guid winnerPlayerId, string? comment)
    {
        var notification = new Notification();
        if(Round.Tournament.IsSuspended)
        {
            notification.AddError(SuspendedTournamentMessage, NotificationErrorKind.Conflict);
            return notification;
        }

        if(Status != BattleStatus.Pending && Status != BattleStatus.Arbitration)
        {
            notification.AddError("Only a pending or arbitration battle can be resolved.",
                NotificationErrorKind.Conflict);
            return notification;
        }

        if(winnerPlayerId != PlayerA.Id && winnerPlayerId != PlayerB.Id)
        {
            notification.AddError("Winner must participate in the battle.");
        }

        var trimmedComment = comment?.Trim();
        if(string.IsNullOrEmpty(trimmedComment) || trimmedComment.Length < 10 || trimmedComment.Length > 500)
        {
            notification.AddError("Comment must contain between 10 and 500 characters.");
        }

        return notification;
    }

    public (SkillLaunch? Launch, Notification Notification) LaunchSkill(Guid actorId, Skill skill,
        PlayerSkill? declaration, DateTime launchedAt)
    {
        var notification = new Notification();
        if(Round.Tournament.IsSuspended)
        {
            notification.AddError(SuspendedTournamentMessage, NotificationErrorKind.Conflict);
            return (null, notification);
        }

        if(Status != BattleStatus.Pending)
        {
            notification.AddError("Skills can only be launched in a pending battle.", NotificationErrorKind.Conflict);
            return (null, notification);
        }

        var player = PlayerA.Id == actorId ? PlayerA : PlayerB.Id == actorId ? PlayerB : null;
        if(player is null)
        {
            notification.AddError("Only a battle participant can launch a skill.", NotificationErrorKind.Forbidden);
            return (null, notification);
        }

        if(CurrentPlayer?.Id != actorId)
        {
            notification.AddError("It is not this player's turn.", NotificationErrorKind.Conflict);
            return (null, notification);
        }

        if(declaration is null || declaration.PlayerId != actorId || declaration.SkillId != skill.Id)
        {
            notification.AddError("Skill is not declared by this player.", NotificationErrorKind.Conflict);
            return (null, notification);
        }

        if(_launches.Any(launch => launch.Player.Id == actorId && launch.Skill.Id == skill.Id))
        {
            notification.AddError("Skill was already launched by this player in the battle.", NotificationErrorKind.Conflict);
            return (null, notification);
        }

        var remainingTurns = 4 - _launches.Count(launch => launch.Player.Id == actorId);
        var remainingRequiredSkills = Round.Tournament.RequiredSkills.Count(requiredSkill =>
            !_launches.Any(launch => launch.Player.Id == actorId && launch.Skill.Id == requiredSkill.Id));
        if(remainingRequiredSkills == remainingTurns &&
           !Round.Tournament.RequiredSkills.Any(requiredSkill => requiredSkill.Id == skill.Id))
        {
            notification.AddError("Remaining turns must be used for required skills.", NotificationErrorKind.Conflict);
            return (null, notification);
        }

        var launch = new SkillLaunch(this, _launches.Count + 1, player, skill, launchedAt);
        _launches.Add(launch);
        if(_launches.Count == 8)
        {
            Status = BattleStatus.Arbitration;
            CurrentPlayer = null;
        }
        else
        {
            CurrentPlayer = player.Id == PlayerA.Id ? PlayerB : PlayerA;
        }

        return (launch, notification);
    }

    public Notification ValidateActiveCommitment()
    {
        var notification = new Notification();
        if(IsUnresolved)
        {
            notification.AddError($"The user has an unresolved battle in tournament '{Round.Tournament.Name}'.",
                NotificationErrorKind.Conflict);
        }

        return notification;
    }

    internal void CancelByTournament()
    {
        if(IsUnresolved)
        {
            Status = BattleStatus.Cancelled;
            CurrentPlayer = null;
        }
    }

    private static User SelectStartingPlayer(User playerA, User playerB, IRandomPlayerSelector randomPlayerSelector)
    {
        if(playerA.Elo == playerB.Elo)
        {
            return randomPlayerSelector.Select(playerA, playerB);
        }

        return playerA.Elo > playerB.Elo ? playerA : playerB;
    }
}
