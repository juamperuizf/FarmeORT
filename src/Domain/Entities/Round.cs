using Domain.Battles;
using Domain.Matchmaking;

namespace Domain.Entities;

public class Round
{
    private readonly List<Battle> _battles = [];

    private Round()
    {
    }

    internal Round(Tournament tournament, int number, IReadOnlyList<PlayerPair> pairs,
        IRandomPlayerSelector randomPlayerSelector)
    {
        Id = Guid.NewGuid();
        Tournament = tournament;
        Number = number;
        _battles.AddRange(pairs.Select(pair => new Battle(this, pair.PlayerA, pair.PlayerB, randomPlayerSelector)));
    }

    public Guid Id { get; private set; }

    public Tournament Tournament { get; private set; } = null!;

    public int Number { get; private set; }

    public IReadOnlyList<Battle> Battles => _battles;

    internal void CancelUnresolvedBattles()
    {
        foreach(var battle in _battles)
        {
            battle.CancelByTournament();
        }
    }
}
