namespace IDataAccess;

public class PlayerStanding(string nickname, int elo, int wins, int losses)
{
    public string Nickname { get; } = nickname;

    public int Elo { get; } = elo;

    public int Wins { get; } = wins;

    public int Losses { get; } = losses;
}
