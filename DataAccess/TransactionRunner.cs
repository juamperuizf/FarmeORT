using System.Data;
using IDataAccess;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace DataAccess;

public class TransactionRunner(FarmeOrtDbContext context) : ITransactionRunner
{
    private const int MaximumAttempts = 3;

    public async Task<T> ExecuteAsync<T>(Func<Task<T>> operation)
    {
        for(var attempt = 1; ; attempt++)
        {
            try
            {
                await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
                var result = await operation();
                await transaction.CommitAsync();
                return result;
            }
            catch(Exception exception)
            {
                context.ChangeTracker.Clear();
                if(attempt >= MaximumAttempts || !IsDeadlock(exception))
                {
                    throw;
                }

                await Task.Delay(TimeSpan.FromMilliseconds(25 * attempt));
            }
        }
    }

    private static bool IsDeadlock(Exception exception)
    {
        for(Exception? cause = exception; cause is not null; cause = cause.InnerException)
        {
            if(cause is SqlException { Number: 1205 })
            {
                return true;
            }
        }

        return false;
    }
}
