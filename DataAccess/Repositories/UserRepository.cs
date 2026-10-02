using Domain.Entities;
using IDataAccess;

namespace DataAccess.Repositories;

public class UserRepository(FarmeOrtDbContext context) : IUserRepository
{
    public bool ExistsByEmail(string email)
    {
        return context.Users.Any(user => user.Email == email);
    }

    public bool ExistsByNickname(string nickname)
    {
        return context.Users.Any(user => user.Nickname == nickname);
    }

    public User? GetByEmail(string email)
    {
        return context.Users.SingleOrDefault(user => user.Email == email);
    }

    public User? GetById(Guid id)
    {
        return context.Users.SingleOrDefault(user => user.Id == id);
    }

    public void Add(User user)
    {
        context.Users.Add(user);
        context.SaveChanges();
    }

    public IReadOnlyList<User> GetAll(UserFilter filter)
    {
        return context.Users.OrderBy(user => user.Nickname).ToList();
    }
}
