using System.Collections.Generic;
using System.Linq;
using HelpDesk.Application.Abstractions.Messaging;
using HelpDesk.Application.Mapping;
using HelpDesk.Infrastructure.Persistence.DbContext;
using Mapster;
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
    static SqlServerDatabase()
    {
        // The handlers map with Mapster, and the mapping rules live in an IRegister that the app
        // picks up through dependency injection. Nothing here runs that registration, so without
        // this line a mapped field such as AssigneeName comes back null.
        TypeAdapterConfig.GlobalSettings.Scan(typeof(MappingConfiguration).Assembly);
    }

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

        // Prove the schema landed in the database the tests are about to use. Without this check a
        // migration that ran somewhere else shows up later as "Invalid object name 'Categories'",
        // which says nothing about the cause.
        var expected = new[] { "Categories", "Tickets", "TicketComments", "TicketHistories", "Users", "UserNotificationDevices" };
        var present = new List<string>();
        await using (var probe = new SqlConnection(builder.ConnectionString))
        {
            await probe.OpenAsync();
            await using var command = probe.CreateCommand();
            command.CommandText = "SELECT name FROM sys.tables";
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
                present.Add(reader.GetString(0));
        }

        var missing = expected.Except(present, StringComparer.OrdinalIgnoreCase).ToList();
        if (missing.Count > 0)
        {
            throw new InvalidOperationException(
                $"The migrated database {builder.InitialCatalog} is missing {string.Join(", ", missing)}. " +
                $"Tables present: {(present.Count == 0 ? "(none)" : string.Join(", ", present))}. " +
                $"Migrations found: {context.Database.GetMigrations().Count()}.");
        }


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
