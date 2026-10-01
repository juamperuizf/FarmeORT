namespace Models;

public class RoundGenerationResponse(int roundNumber, IReadOnlyList<BattleCreatedResponse> battles)
{
    public int RoundNumber { get; } = roundNumber;

    public IReadOnlyList<BattleCreatedResponse> Battles { get; } = battles;
}
