using IDataAccess;

namespace TestBusinessLogic;

internal sealed class TransactionRunnerStub : ITransactionRunner
{
    public int Executions { get; private set; }

    public bool IsExecuting { get; private set; }

    public async Task<T> ExecuteAsync<T>(Func<Task<T>> operation)
    {
        Executions++;
        IsExecuting = true;
        try
        {
            return await operation();
        }
        finally
        {
            IsExecuting = false;
        }
    }
}
