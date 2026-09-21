using Domain.Entities;
using IDataAccess;
using Microsoft.EntityFrameworkCore;

namespace DataAccess;

public class UserRepository(FarmeOrtDbContext context) : IUserRepository
{
    public async Task<bool> ExistsByEmailAsync(string email)
    {
        return await context.Users.AnyAsync(user => user.Email == email);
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
