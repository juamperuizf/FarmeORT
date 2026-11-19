using Domain.Entities;

namespace IDataAccess;

public interface IUserRepository
{
    bool ExistsByEmail(string email);

    bool ExistsByEmail(string email, Guid excludedUserId);

    bool ExistsByNickname(string nickname);

    bool ExistsByNickname(string nickname, Guid excludedUserId);

    User? GetByEmail(string email);

    User? GetById(Guid id);

    void Add(User user);

    void Update(User user);

    IReadOnlyList<User> GetAll(UserFilter filter);
}
