using Npgsql;

namespace HelpDesk.Infrastructure.Persistence;

/// <summary>
/// Chooses the EF Core provider at startup. SQL Server stays the default, so the existing
/// local setup is unchanged. PostgreSQL is used when <c>Database:Provider</c> is set to
/// Postgres, or when the connection string is a <c>postgres://</c> URL, which is the form
/// hosts such as Render inject.
/// </summary>
public static class DatabaseProvider
{
    public const string SqlServer = "SqlServer";
    public const string Postgres = "Postgres";

    public static string Resolve(IConfiguration configuration, string? connectionString)
    {
        var configured = configuration["Database:Provider"];

        if (!string.IsNullOrWhiteSpace(configured))
        {
            var value = configured.Trim();

            if (IsPostgres(value))
                return Postgres;

            if (value.Equals(SqlServer, StringComparison.OrdinalIgnoreCase))
                return SqlServer;

            throw new InvalidOperationException(
                $"Database:Provider must be '{SqlServer}' or '{Postgres}', but was '{configured}'.");
        }

        return IsPostgresUrl(connectionString) ? Postgres : SqlServer;
    }

    /// <summary>
    /// Turns a <c>postgres://user:password@host:port/database</c> URL into the keyword form
    /// Npgsql expects. Keyword connection strings are returned untouched.
    /// </summary>
    public static string NormalizePostgresConnectionString(string? connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "ConnectionStrings:DefaultConnection is required when Database:Provider is Postgres.");
        }

        if (!IsPostgresUrl(connectionString))
            return connectionString;

        var uri = new Uri(connectionString);
        var credentials = uri.UserInfo.Split(':', 2);

        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.IsDefaultPort ? 5432 : uri.Port,
            Database = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/')),
            Username = Uri.UnescapeDataString(credentials[0]),
            Password = credentials.Length > 1 ? Uri.UnescapeDataString(credentials[1]) : string.Empty
        };

        // Hosts that hand out a public URL ask for TLS in the query string; internal
        // URLs usually do not, and Npgsql's default (Prefer) covers both.
        if (uri.Query.Contains("sslmode=require", StringComparison.OrdinalIgnoreCase))
            builder.SslMode = SslMode.Require;

        return builder.ConnectionString;
    }

    private static bool IsPostgres(string provider) =>
        provider.Equals(Postgres, StringComparison.OrdinalIgnoreCase)
        || provider.Equals("PostgreSQL", StringComparison.OrdinalIgnoreCase)
        || provider.Equals("Npgsql", StringComparison.OrdinalIgnoreCase);

    private static bool IsPostgresUrl(string? connectionString) =>
        !string.IsNullOrWhiteSpace(connectionString)
        && (connectionString.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase)
            || connectionString.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase));
}
