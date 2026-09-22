using Domain.Entities;

namespace IDataAccess;

public interface IUserRepository
{
    Task<bool> ExistsByEmailAsync(string email);

    Task<bool> ExistsByNicknameAsync(string nickname);

    Task<User?> GetByEmailAsync(string email);

    Task AddAsync(User user);
}
