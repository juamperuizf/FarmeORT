using Domain.Entities;

namespace IDataAccess;

public interface IUserRepository
{
    bool ExistsByEmail(string email);

    bool ExistsByNickname(string nickname);

    User? GetByEmail(string email);

    User? GetById(Guid id);

    void Add(User user);

    IReadOnlyList<User> GetAll(UserFilter filter);
}
