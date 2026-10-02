namespace Models;

public class ResolveBattleResponse(string status, string winnerNickname, int eloChangePlayerA,
    int eloChangePlayerB, int newEloPlayerA, int newEloPlayerB)
{
    public string Status { get; } = status;

    public string WinnerNickname { get; } = winnerNickname;

    public int EloChangePlayerA { get; } = eloChangePlayerA;

    public int EloChangePlayerB { get; } = eloChangePlayerB;

    public int NewEloPlayerA { get; } = newEloPlayerA;

    public int NewEloPlayerB { get; } = newEloPlayerB;
}
