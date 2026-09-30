using IDataAccess;

namespace TestBusinessLogic;

internal sealed class TransactionRunnerStub : ITransactionRunner
{
    public int Executions { get; private set; }

    public Task<T> ExecuteAsync<T>(Func<Task<T>> operation)
    {
        Executions++;
        return operation();
    }
}
