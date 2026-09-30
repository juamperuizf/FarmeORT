namespace IDataAccess;

public interface ITransactionRunner
{
    Task<T> ExecuteAsync<T>(Func<Task<T>> operation);
}
