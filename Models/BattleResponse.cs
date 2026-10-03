namespace Models;

public class BattleResponse(Guid id, int round, PlayerSummaryResponse playerA, PlayerSummaryResponse playerB,
    string status, string? currentPlayerNickname, string? winnerNickname)
{
    public Guid Id { get; } = id;

    public int Round { get; } = round;

    public PlayerSummaryResponse PlayerA { get; } = playerA;

    public PlayerSummaryResponse PlayerB { get; } = playerB;

    public string Status { get; } = status;

    public string? CurrentPlayerNickname { get; } = currentPlayerNickname;

    public string? WinnerNickname { get; } = winnerNickname;
}
