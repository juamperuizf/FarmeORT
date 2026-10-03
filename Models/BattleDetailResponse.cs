namespace Models;

public class BattleDetailResponse(Guid id, int round, PlayerSummaryResponse playerA, PlayerSummaryResponse playerB,
    string status, string? currentPlayerNickname, string? winnerNickname, string? comment, int? eloChangePlayerA,
    int? eloChangePlayerB, IReadOnlyList<SkillLaunchResponse> launches)
{
    public Guid Id { get; } = id;

    public int Round { get; } = round;

    public PlayerSummaryResponse PlayerA { get; } = playerA;

    public PlayerSummaryResponse PlayerB { get; } = playerB;

    public string Status { get; } = status;

    public string? CurrentPlayerNickname { get; } = currentPlayerNickname;

    public string? WinnerNickname { get; } = winnerNickname;

    public string? Comment { get; } = comment;

    public int? EloChangePlayerA { get; } = eloChangePlayerA;

    public int? EloChangePlayerB { get; } = eloChangePlayerB;

    public IReadOnlyList<SkillLaunchResponse> Launches { get; } = launches;
}
