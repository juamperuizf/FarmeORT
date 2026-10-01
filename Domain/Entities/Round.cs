namespace Domain.Entities;

public class Round
{
    private readonly List<Battle> _battles = [];

    public Guid Id { get; private set; }

    public Tournament Tournament { get; private set; } = null!;

    public int Number { get; private set; }

    public IReadOnlyList<Battle> Battles => _battles;
}
