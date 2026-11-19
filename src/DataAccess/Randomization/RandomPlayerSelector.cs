using Domain.Battles;
using Domain.Entities;

namespace DataAccess.Randomization;

public class RandomPlayerSelector(Random random) : IRandomPlayerSelector
{
    public User Select(User playerA, User playerB)
    {
        return random.Next(2) == 0 ? playerA : playerB;
    }
}
