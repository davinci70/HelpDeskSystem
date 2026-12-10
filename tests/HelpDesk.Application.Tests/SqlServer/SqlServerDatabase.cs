using HelpDesk.Application.Tests.Common;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Application.Tests.SqlServer;

/// <summary>
/// A throwaway SQL Server database for one test. The connection string comes from
/// <c>HELPDESK_TEST_SQL</c> and only the database name is swapped, so the server can be a local
/// container or the one the CI job starts.
/// </summary>
public sealed class SqlServerDatabase
{
    public static string? ConnectionString =>
        Environment.GetEnvironmentVariable("HELPDESK_TEST_SQL");

    public async Task UsingDatabaseAsync(Func<TestApplicationDbContext, Task> test)
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            throw new InvalidOperationException("HELPDESK_TEST_SQL is not set.");

        var builder = new SqlConnectionStringBuilder(ConnectionString)
        {
            InitialCatalog = $"HelpDeskTests_{Guid.NewGuid():N}",
            TrustServerCertificate = true,

            // A pooled connection would still hold the database open when the test tries to drop it.
            Pooling = false
        };

        var options = new DbContextOptionsBuilder<TestApplicationDbContext>()
            .UseSqlServer(builder.ConnectionString, sqlServer =>
                // The migrations live with the real context, not with this test context.
                sqlServer.MigrationsAssembly(
                    typeof(HelpDesk.Infrastructure.Persistence.DbContext.ApplicationDbContext).Assembly.FullName))
            .Options;

        await using var context = new TestApplicationDbContext(options);

        // Migrate, not EnsureCreated: the tests must run against the schema a deployment creates.
        await context.Database.MigrateAsync();

        try
        {
            await test(context);
        }
        finally
        {
            try
            {
                await context.Database.EnsureDeletedAsync();
            }
            catch (SqlException)
            {
                // A database left behind on a throwaway server must not fail a test that passed.
            }
        }
    }
}
