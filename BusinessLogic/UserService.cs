using Domain.Entities;
using Domain.Enums;
using Domain.Shared.Validation;
using IBusinessLogic;
using IDataAccess;
using Models;

namespace BusinessLogic;

public class UserService(IUserRepository userRepository, IPasswordHasher passwordHasher) : IUserService
{
    public async Task<(User? User, Notification Notification)> RegisterUser(RegisterUserRequest request)
    {
        var passwordHash = passwordHasher.Hash(request.Password);

        var (user, notification) = User.Create(request.Name, request.Surname, request.Email,
            request.Nickname, passwordHash, request.Birthday, Role.Player);

        if(notification.HasErrors)
        {
            return (null, notification);
        }

        await userRepository.AddAsync(user!);

        return (user, notification);
    }
}
