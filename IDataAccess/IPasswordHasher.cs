namespace IDataAccess;

public interface IPasswordHasher
{
    string Hash(string password);
}
