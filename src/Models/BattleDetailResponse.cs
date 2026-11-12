namespace Models;

public class BattleDetailResponse(Guid id, Guid tournamentId, int round, BattleParticipantResponse playerA,
    BattleParticipantResponse playerB, string status, Guid? currentPlayerId, string? currentPlayerNickname,
    string? winnerNickname, string? comment, int? eloChangePlayerA, int? eloChangePlayerB,
    IReadOnlyList<SkillLaunchResponse> launches)
{
    public Guid Id { get; } = id;

    public Guid TournamentId { get; } = tournamentId;

    public int Round { get; } = round;

    public BattleParticipantResponse PlayerA { get; } = playerA;

    public BattleParticipantResponse PlayerB { get; } = playerB;

    public string Status { get; } = status;

    public Guid? CurrentPlayerId { get; } = currentPlayerId;

    public string? CurrentPlayerNickname { get; } = currentPlayerNickname;

    public string? WinnerNickname { get; } = winnerNickname;

    public string? Comment { get; } = comment;

    public int? EloChangePlayerA { get; } = eloChangePlayerA;

    public int? EloChangePlayerB { get; } = eloChangePlayerB;

    public IReadOnlyList<SkillLaunchResponse> Launches { get; } = launches;
}
