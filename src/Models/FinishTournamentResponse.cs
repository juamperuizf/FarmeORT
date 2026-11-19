namespace Models;

public class FinishTournamentResponse(Guid id, string status, Guid championId, string championNickname)
{
    public Guid Id { get; } = id;

    public string Status { get; } = status;

    public Guid ChampionId { get; } = championId;

    public string ChampionNickname { get; } = championNickname;
}
