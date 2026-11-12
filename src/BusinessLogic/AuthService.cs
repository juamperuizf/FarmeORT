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
            notification.AddError("El correo electrónico no puede ser nulo ni vacío.");
        }

        if(string.IsNullOrWhiteSpace(request.Password))
        {
            notification.AddError("La contraseña no puede ser nula ni vacía.");
        }

        if(notification.HasErrors)
        {
            return (null, notification);
        }

        var user = userRepository.GetByEmail(request.Email);
        if(user is null || !passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            notification.AddError("Credenciales inválidas.", NotificationErrorKind.AuthenticationFailed);
            return (null, notification);
        }

        var token = tokenGenerator.GenerateToken(user.Id, user.Role);
        var response = new LoginResponse(token, user.Id, user.Role.ToString());

        return (response, notification);
    }
}
