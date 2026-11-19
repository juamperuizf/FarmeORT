namespace Models;

public class LaunchSkillResponse(Guid id, int turnNumber, string battleStatus, string? nextPlayerNickname)
{
    public Guid Id { get; } = id;

    public int TurnNumber { get; } = turnNumber;

    public string BattleStatus { get; } = battleStatus;

    public string? NextPlayerNickname { get; } = nextPlayerNickname;
}
