namespace Models;

public class EnrollmentResponse(Guid id, string playerNickname, int playerElo, Guid tournamentId,
    string tournamentName, string status, DateTime registeredAt)
{
    public Guid Id { get; } = id;

    public string PlayerNickname { get; } = playerNickname;

    public int PlayerElo { get; } = playerElo;

    public Guid TournamentId { get; } = tournamentId;

    public string TournamentName { get; } = tournamentName;

    public string Status { get; } = status;

    public DateTime RegisteredAt { get; } = registeredAt;
}
