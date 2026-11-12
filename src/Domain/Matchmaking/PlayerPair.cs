using Domain.Entities;

namespace Domain.Matchmaking;

public class PlayerPair(User playerA, User playerB)
{
    public User PlayerA { get; } = playerA;

    public User PlayerB { get; } = playerB;
}
