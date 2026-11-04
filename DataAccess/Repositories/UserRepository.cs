using Domain.Entities;
using IDataAccess;

namespace DataAccess.Repositories;

public class UserRepository(FarmeOrtDbContext context) : IUserRepository
{
    public bool ExistsByEmail(string email)
    {
        return context.Users.Any(user => user.Email == email);
    }

    public bool ExistsByEmail(string email, Guid excludedUserId)
    {
        return context.Users.Any(user => user.Email == email && user.Id != excludedUserId);
    }

    public bool ExistsByNickname(string nickname, Guid excludedUserId)
    {
        return context.Users.Any(user => user.Nickname == nickname && user.Id != excludedUserId);
    }

    public void Update(User user)
    {
        context.Users.Update(user);
        context.SaveChanges();
    }

    public bool ExistsByNickname(string nickname)
    {
        return context.Users.Any(user => user.Nickname == nickname);
    }

    public User? GetByEmail(string email)
    {
        return context.Users.SingleOrDefault(user => user.Email == email && user.IsActive);
    }

    public User? GetById(Guid id)
    {
        return context.Users.SingleOrDefault(user => user.Id == id && user.IsActive);
    }

    public void Add(User user)
    {
        context.Users.Add(user);
        context.SaveChanges();
    }

    public IReadOnlyList<User> GetAll(UserFilter filter)
    {
        var users = context.Users.Where(user => user.IsActive);

        if(!string.IsNullOrWhiteSpace(filter.Name))
        {
            var name = filter.Name.ToUpperInvariant();
            users = users.Where(user => user.Name.ToUpper().Contains(name));
        }

        if(!string.IsNullOrWhiteSpace(filter.LastName))
        {
            var lastName = filter.LastName.ToUpperInvariant();
            users = users.Where(user => user.Surname.ToUpper().Contains(lastName));
        }

        if(!string.IsNullOrWhiteSpace(filter.Nickname))
        {
            var nickname = filter.Nickname.ToUpperInvariant();
            users = users.Where(user => user.Nickname.ToUpper().Contains(nickname));
        }

        if(filter.Role is not null)
        {
            users = users.Where(user => user.Role == filter.Role);
        }

        return users.OrderBy(user => user.Nickname).ToList();
    }
}
