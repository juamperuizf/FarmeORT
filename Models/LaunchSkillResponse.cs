namespace Models;

public class LaunchSkillResponse(int turnNumber, string battleStatus, string? nextPlayerNickname)
{
    public int TurnNumber { get; } = turnNumber;

    public string BattleStatus { get; } = battleStatus;

    public string? NextPlayerNickname { get; } = nextPlayerNickname;
}
