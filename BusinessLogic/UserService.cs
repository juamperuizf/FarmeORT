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

    public (User? User, Notification Notification) RegisterUser(RegisterUserRequest request)
    {
        var notification = new Notification();

        ValidatePassword(request.Password, notification);

        if(userRepository.ExistsByEmail(request.Email))
        {
            notification.AddError("Email is already registered.", NotificationErrorKind.Conflict);
        }

        if(userRepository.ExistsByNickname(request.Nickname))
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

        userRepository.Add(user!);

        return (user, notification);
    }

    public (User? User, Notification Notification) CreateUser(CreateUserRequest request)
    {
        throw new NotImplementedException();
    }

    public IReadOnlyList<User> GetUsers(GetUsersQuery query)
    {
        var filter = new UserFilter(query.Name, query.LastName, query.Nickname);

        return userRepository.GetAll(filter);
    }

    public (User? User, Notification Notification) GetUser(Guid id)
    {
        var user = userRepository.GetById(id);
        var notification = new Notification();
        if(user is null)
        {
            notification.AddError("User was not found.", NotificationErrorKind.NotFound);
        }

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
