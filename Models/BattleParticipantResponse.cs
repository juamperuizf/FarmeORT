namespace Models;

public class BattleParticipantResponse(Guid id, string nickname, int elo)
{
    public Guid Id { get; } = id;

    public string Nickname { get; } = nickname;

    public int Elo { get; } = elo;
}
