namespace Models;

public class BattleResponse(Guid id, int round, BattleParticipantResponse playerA, BattleParticipantResponse playerB,
    string status, string? currentPlayerNickname, string? winnerNickname)
{
    public Guid Id { get; } = id;

    public int Round { get; } = round;

    public BattleParticipantResponse PlayerA { get; } = playerA;

    public BattleParticipantResponse PlayerB { get; } = playerB;

    public string Status { get; } = status;

    public string? CurrentPlayerNickname { get; } = currentPlayerNickname;

    public string? WinnerNickname { get; } = winnerNickname;
}
