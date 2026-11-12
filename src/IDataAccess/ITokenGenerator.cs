using Domain.Enums;

namespace IDataAccess;

public interface ITokenGenerator
{
    string GenerateToken(Guid userId, Role role);
}
