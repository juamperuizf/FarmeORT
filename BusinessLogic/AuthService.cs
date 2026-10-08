using Domain.Enums;
using Domain.Shared.Validation;
using IBusinessLogic;
using IDataAccess;
using Models;

namespace BusinessLogic;

public class AuthService(IUserRepository userRepository, IPasswordHasher passwordHasher, ITokenGenerator tokenGenerator)
    : IAuthService
{
    public bool IsCurrentUser(Guid userId, Role role)
    {
        var user = userRepository.GetById(userId);
        return user is { IsActive: true } && user.Role == role;
    }

    public (LoginResponse? Response, Notification Notification) Login(LoginRequest request)
    {
        var notification = new Notification();

        if(string.IsNullOrWhiteSpace(request.Email))
        {
            notification.AddError("Email can't be null or empty.");
        }

        if(string.IsNullOrWhiteSpace(request.Password))
        {
            notification.AddError("Password can't be null or empty.");
        }

        if(notification.HasErrors)
        {
            return (null, notification);
        }

        var user = userRepository.GetByEmail(request.Email);
        if(user is null || !passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            notification.AddError("Invalid credentials.", NotificationErrorKind.AuthenticationFailed);
            return (null, notification);
        }

        var token = tokenGenerator.GenerateToken(user.Id, user.Role);
        var response = new LoginResponse(token, user.Id, user.Role.ToString());

        return (response, notification);
    }
}
