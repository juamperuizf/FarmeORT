namespace Models;

public class BattleCreatedResponse(Guid id, string playerANickname, string playerBNickname, string startingPlayerNickname)
{
    public Guid Id { get; } = id;

    public string PlayerANickname { get; } = playerANickname;

    public string PlayerBNickname { get; } = playerBNickname;

    public string StartingPlayerNickname { get; } = startingPlayerNickname;
}
