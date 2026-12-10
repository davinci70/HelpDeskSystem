using System.Collections.Generic;
using HelpDesk.Application.Abstractions.Messaging;
using HelpDesk.Infrastructure.Persistence.DbContext;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace HelpDesk.Application.Tests.SqlServer;

/// <summary>
/// A throwaway SQL Server database for one test, built from the real migrations. The connection
/// string comes from <c>HELPDESK_TEST_SQL</c> and only the database name is swapped, so the server
/// can be a local container or the one the CI job starts.
/// </summary>
public sealed class SqlServerDatabase
{
    public static string? ConnectionString =>
        Environment.GetEnvironmentVariable("HELPDESK_TEST_SQL");

    public async Task UsingDatabaseAsync(Func<ApplicationDbContext, Task> test)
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

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(builder.ConnectionString)
            .Options;

        // The real context, so the tests run against the migrations a deployment applies. The
        // dispatcher does nothing here: these tests are about the queries, not the event handlers.
        await using var context = new ApplicationDbContext(options, Mock.Of<IDomainEventDispatcher>());

        await context.Database.MigrateAsync();

        // TEMPORARY DIAGNOSTIC
        var tables = new List<string>();
        var applied = new List<string>();
        var pending = new List<string>();
        try
        {
            await using var probe = new SqlConnection(builder.ConnectionString);
            await probe.OpenAsync();
            await using var cmd = probe.CreateCommand();
            cmd.CommandText = "SELECT DB_NAME() AS db, (SELECT COUNT(*) FROM sys.tables) AS tables, (SELECT STRING_AGG(name, ',') FROM sys.tables) AS names";
            await using var reader = await cmd.ExecuteReaderAsync();
            await reader.ReadAsync();
            tables.Add($"db={reader.GetString(0)}");
            tables.Add($"tables={reader.GetInt32(1)}");
            tables.Add(reader.IsDBNull(2) ? "names=(none)" : $"names={reader.GetString(2)}");
        }
        catch (Exception ex)
        {
            tables.Add($"probe failed: {ex.GetType().Name}: {ex.Message}");
        }

        applied.AddRange(await context.Database.GetAppliedMigrationsAsync());
        pending.AddRange(await context.Database.GetPendingMigrationsAsync());

        throw new InvalidOperationException(
            $"DIAG {string.Join(" ", tables)} migrations={context.Database.GetMigrations().Count()} " +
            $"applied={applied.Count} pending={pending.Count} " +
            $"conn={builder.ConnectionString.Replace(builder.Password, "***")}");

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
