namespace Models;

public class RankingEntryResponse(int position, string nickname, int elo, int wins, int losses)
{
    public int Position { get; } = position;

    public string Nickname { get; } = nickname;

    public int Elo { get; } = elo;

    public int Wins { get; } = wins;

    public int Losses { get; } = losses;
}
