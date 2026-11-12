namespace Models;

public class MyBattleResponse(Guid id, string tournamentName, int round, string opponentNickname, string status,
    bool isMyTurn, string tournamentStatus)
{
    public Guid Id { get; } = id;

    public string TournamentName { get; } = tournamentName;

    public int Round { get; } = round;

    public string OpponentNickname { get; } = opponentNickname;

    public string Status { get; } = status;

    public bool IsMyTurn { get; } = isMyTurn;

    public string TournamentStatus { get; } = tournamentStatus;
}
