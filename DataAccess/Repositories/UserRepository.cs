using Domain.Entities;
using IDataAccess;
using Microsoft.EntityFrameworkCore;

namespace DataAccess.Repositories;

public class UserRepository(FarmeOrtDbContext context) : IUserRepository
{
    public async Task<bool> ExistsByEmailAsync(string email)
    {
        return await context.Users.AnyAsync(user => user.Email == email);
    }

    public async Task<bool> ExistsByNicknameAsync(string nickname)
    {
        return await context.Users.AnyAsync(user => user.Nickname == nickname);
    }

    public async Task<User?> GetByEmailAsync(string email)
    {
        return await context.Users.SingleOrDefaultAsync(user => user.Email == email);
    }

    public async Task<User?> GetByIdAsync(Guid id)
    {
        return await context.Users.SingleOrDefaultAsync(user => user.Id == id);
    }

    public async Task AddAsync(User user)
    {
        context.Users.Add(user);
        await context.SaveChangesAsync();
    }
}
