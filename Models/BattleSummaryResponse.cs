namespace Models;

public class BattleSummaryResponse(Guid id, string playerANickname, string playerBNickname, string? winnerNickname,
    string status)
{
    public Guid Id { get; } = id;

    public string PlayerANickname { get; } = playerANickname;

    public string PlayerBNickname { get; } = playerBNickname;

    public string? WinnerNickname { get; } = winnerNickname;

    public string Status { get; } = status;
}
