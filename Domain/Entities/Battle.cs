using Domain.Battles;
using Domain.Enums;

namespace Domain.Entities;

public class Battle
{
    private Battle()
    {
    }

    internal Battle(Round round, User playerA, User playerB, IRandomPlayerSelector randomPlayerSelector)
    {
        Id = Guid.NewGuid();
        Round = round;
        PlayerA = playerA;
        PlayerB = playerB;
        StartingPlayer = SelectStartingPlayer(playerA, playerB, randomPlayerSelector);
        CurrentPlayer = StartingPlayer;
        Status = BattleStatus.Pending;
    }

    public Guid Id { get; private set; }

    public Round Round { get; private set; } = null!;

    public User PlayerA { get; private set; } = null!;

    public User PlayerB { get; private set; } = null!;

    public User StartingPlayer { get; private set; } = null!;

    public User CurrentPlayer { get; private set; } = null!;

    public BattleStatus Status { get; private set; }

    public User? Winner { get; private set; }

    internal void CancelByTournament()
    {
        if(Status == BattleStatus.Pending || Status == BattleStatus.Arbitration)
        {
            Status = BattleStatus.Cancelled;
        }
    }

    private static User SelectStartingPlayer(User playerA, User playerB, IRandomPlayerSelector randomPlayerSelector)
    {
        if(playerA.Elo == playerB.Elo)
        {
            return randomPlayerSelector.Select(playerA, playerB);
        }

        return playerA.Elo > playerB.Elo ? playerA : playerB;
    }
}
