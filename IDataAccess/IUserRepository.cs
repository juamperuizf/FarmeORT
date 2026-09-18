using Domain.Entities;

namespace IDataAccess;

public interface IUserRepository
{
    Task AddAsync(User user);
}
