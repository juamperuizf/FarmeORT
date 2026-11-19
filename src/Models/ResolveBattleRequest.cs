namespace Models;

public class ResolveBattleRequest(Guid winnerPlayerId, string comment)
{
    public Guid WinnerPlayerId { get; } = winnerPlayerId;

    public string Comment { get; } = comment;
}
