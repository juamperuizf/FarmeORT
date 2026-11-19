using Domain.Entities;

namespace Domain.Battles;

public interface IRandomPlayerSelector
{
    User Select(User playerA, User playerB);
}
