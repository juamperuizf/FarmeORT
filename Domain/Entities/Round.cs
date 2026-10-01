using Domain.Matchmaking;

namespace Domain.Entities;

public class Round
{
    private readonly List<Battle> _battles = [];

    private Round()
    {
    }

    internal Round(Tournament tournament, int number, IReadOnlyList<PlayerPair> pairs)
    {
        Id = Guid.NewGuid();
        Tournament = tournament;
        Number = number;
        _battles.AddRange(pairs.Select(pair => new Battle(this, pair.PlayerA, pair.PlayerB)));
    }

    public Guid Id { get; private set; }

    public Tournament Tournament { get; private set; } = null!;

    public int Number { get; private set; }

    public IReadOnlyList<Battle> Battles => _battles;
}
