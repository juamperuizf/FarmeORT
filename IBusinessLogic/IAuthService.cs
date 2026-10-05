using Domain.Enums;
using Domain.Shared.Validation;
using Models;

namespace IBusinessLogic;

public interface IAuthService
{
    (LoginResponse? Response, Notification Notification) Login(LoginRequest request);

    bool IsCurrentUser(Guid userId, Role role);
}
