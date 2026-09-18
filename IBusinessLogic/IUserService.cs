using Domain.Entities;
using Domain.Shared.Validation;
using Models;

namespace IBusinessLogic;

public interface IUserService
{
    Task<(User? User, Notification Notification)> RegisterUser(RegisterUserRequest request);
}
