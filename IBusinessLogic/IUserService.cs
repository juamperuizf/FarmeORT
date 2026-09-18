using Domain.Entities;
using Models;

namespace IBusinessLogic;

public interface IUserService
{
    Task<User> RegisterUser(RegisterUserRequest request);
}
