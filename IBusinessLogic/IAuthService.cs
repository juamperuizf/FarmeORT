using Domain.Shared.Validation;
using Models;

namespace IBusinessLogic;

public interface IAuthService
{
    Task<(LoginResponse? Response, Notification Notification)> Login(LoginRequest request);
}
