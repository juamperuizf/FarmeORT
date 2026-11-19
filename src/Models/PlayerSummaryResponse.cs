namespace Models;

public class PlayerSummaryResponse(string nickname, int elo)
{
    public string Nickname { get; } = nickname;

    public int Elo { get; } = elo;
}
