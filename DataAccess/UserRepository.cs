using Domain.Entities;
using IDataAccess;

namespace DataAccess;

public class UserRepository(FarmeOrtDbContext context) : IUserRepository
{
    public Task<bool> ExistsByEmailAsync(string email)
    {
        throw new NotImplementedException();
    }

    public Task<bool> ExistsByNicknameAsync(string nickname)
    {
        throw new NotImplementedException();
    }

    public async Task AddAsync(User user)
    {
        context.Users.Add(user);
        await context.SaveChangesAsync();
    }
}
