using DataAccess;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace TestAPI;

internal sealed class SqlServerTestDatabase(string connectionString) : IAsyncDisposable
{
    private const string DatabasePrefix = "FarmeOrt_Pr12_Test_";

    public string ConnectionString { get; } = connectionString;

    public static async Task<SqlServerTestDatabase> CreateAsync()
    {
        var configured = Environment.GetEnvironmentVariable("FARMEORT_TEST_SQLSERVER_CONNECTION");
        if(string.IsNullOrWhiteSpace(configured))
        {
            Assert.Inconclusive("Set FARMEORT_TEST_SQLSERVER_CONNECTION to run isolated SQL Server integration tests.");
        }

        var builder = new SqlConnectionStringBuilder(configured)
        {
            InitialCatalog = DatabasePrefix + Guid.NewGuid().ToString("N"),
            Pooling = false,
            ConnectTimeout = 5,
        };
        var database = new SqlServerTestDatabase(builder.ConnectionString);
        try
        {
            await using var context = database.CreateContext();
            await context.Database.MigrateAsync();
            return database;
        }
        catch
        {
            await database.DisposeAsync();
            throw;
        }
    }

    public FarmeOrtDbContext CreateContext()
    {
        return new FarmeOrtDbContext(new DbContextOptionsBuilder<FarmeOrtDbContext>()
            .UseSqlServer(ConnectionString).Options);
    }

    public async ValueTask DisposeAsync()
    {
        var name = new SqlConnectionStringBuilder(ConnectionString).InitialCatalog;
        if(!name.StartsWith(DatabasePrefix, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Only isolated test databases may be removed.");
        }

        await using var context = CreateContext();
        await context.Database.EnsureDeletedAsync();
    }
}
