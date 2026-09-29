using Domain.Entities;
using Domain.Enums;
using Domain.Shared.Validation;
using IBusinessLogic;
using IDataAccess;
using Models;

namespace BusinessLogic;

public class UserService(IUserRepository userRepository, IPasswordHasher passwordHasher) : IUserService
{
    private const int MinimumPasswordLength = 15;
    private const int MaximumPasswordLength = 25;

    public async Task<(User? User, Notification Notification)> RegisterUser(RegisterUserRequest request)
    {
        var notification = new Notification();

        ValidatePassword(request.Password, notification);

        if(await userRepository.ExistsByEmailAsync(request.Email))
        {
            notification.AddError("Email is already registered.", NotificationErrorKind.Conflict);
        }

        if(await userRepository.ExistsByNicknameAsync(request.Nickname))
        {
            notification.AddError("Nickname is already registered.", NotificationErrorKind.Conflict);
        }

        var passwordHash = notification.HasErrors ? string.Empty : passwordHasher.Hash(request.Password);
        var (user, domainNotification) = User.Create(request.Name, request.Surname, request.Email,
            request.Nickname, passwordHash, request.Birthday, Role.Player);

        notification.Merge(domainNotification);

        if(notification.HasErrors)
        {
            return (null, notification);
        }

        await userRepository.AddAsync(user!);

        return (user, notification);
    }

    private static void ValidatePassword(string password, Notification notification)
    {
        if(string.IsNullOrEmpty(password))
        {
            notification.AddError("Password can't be null or empty.");
            return;
        }

        if(password.Length < MinimumPasswordLength || password.Length > MaximumPasswordLength)
        {
            notification.AddError("Password needs to be between 15 and 25 characters.");
        }

        if(!password.Any(char.IsUpper))
        {
            notification.AddError("Password needs at least one uppercase letter.");
        }

        if(!password.Any(char.IsLower))
        {
            notification.AddError("Password needs at least one lowercase letter.");
        }

        if(!password.Any(char.IsDigit))
        {
            notification.AddError("Password needs at least one number.");
        }

        if(password.All(char.IsLetterOrDigit))
        {
            notification.AddError("Password needs at least one symbol.");
        }
    }
}
