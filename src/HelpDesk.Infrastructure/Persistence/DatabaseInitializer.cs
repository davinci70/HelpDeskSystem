using Microsoft.Extensions.Logging;

namespace HelpDesk.Infrastructure.Persistence;

/// <summary>
/// Applies migrations and, when asked, the demo seed on startup. Both are off by default, so a
/// normal run against an existing database behaves exactly as before; a deployment turns them on
/// with <c>Database:MigrateOnStartup</c> and <c>Database:SeedDemoData</c>.
/// </summary>
public static class DatabaseInitializer
{
    public static async Task InitializeAsync(
        IServiceProvider services,
        IConfiguration configuration,
        ILogger logger,
        CancellationToken cancellationToken = default)
    {
        var migrateOnStartup = ReadFlag(configuration, "Database:MigrateOnStartup");
        var seedDemoData = ReadFlag(configuration, "Database:SeedDemoData");

        if (!migrateOnStartup && !seedDemoData)
            return;

        await using var scope = services.CreateAsyncScope();

        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        if (migrateOnStartup)
        {
            logger.LogInformation("Applying database migrations...");

            await db.Database.MigrateAsync(cancellationToken);

            logger.LogInformation("Database migrations applied.");
        }

        if (seedDemoData)
        {
            var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();

            await DemoDataSeeder.SeedAsync(db, passwordHasher, logger, cancellationToken);
        }
    }

    private static bool ReadFlag(IConfiguration configuration, string key) =>
        bool.TryParse(configuration[key], out var enabled) && enabled;
}
