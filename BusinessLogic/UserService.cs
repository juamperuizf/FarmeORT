using Domain.Entities;
using Domain.Enums;
using IBusinessLogic;
using IDataAccess;
using Models;

namespace BusinessLogic;

public class UserService(IUserRepository userRepository, IPasswordHasher passwordHasher) : IUserService
{
    public async Task<User> RegisterUser(RegisterUserRequest request)
    {
        var passwordHash = passwordHasher.Hash(request.Password);

        var user = new User(request.Name, request.Surname, request.Email, request.Nickname,
            passwordHash, request.Birthday, Role.Player);

        await userRepository.AddAsync(user);

        return user;
    }
}
