namespace HelpDesk.Infrastructure.Persistence.DbContext;

/// <summary>
/// The same model as <see cref="ApplicationDbContext"/>, registered when the API runs on
/// PostgreSQL. EF Core keeps one migration set per context type, so the SQL Server migrations
/// in <c>Persistence/Migrations</c> and the PostgreSQL migrations in
/// <c>Persistence/PostgresMigrations</c> can live in one assembly without either provider
/// trying to apply the other's SQL.
/// </summary>
public sealed class PostgresApplicationDbContext : ApplicationDbContext
{
    public PostgresApplicationDbContext(
        DbContextOptions<PostgresApplicationDbContext> options,
        IDomainEventDispatcher dispatcher) : base(options, dispatcher)
    {
    }
}
