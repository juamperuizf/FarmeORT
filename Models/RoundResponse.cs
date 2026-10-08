namespace Models;

public class RoundResponse(int number, IReadOnlyList<BattleSummaryResponse> battles)
{
    public int Number { get; } = number;

    public IReadOnlyList<BattleSummaryResponse> Battles { get; } = battles;
}
