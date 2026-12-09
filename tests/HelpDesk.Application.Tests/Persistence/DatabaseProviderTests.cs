using FluentAssertions;
using HelpDesk.Infrastructure.Persistence;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace HelpDesk.Application.Tests.Persistence;

public sealed class DatabaseProviderTests
{
    private const string SqlServerConnection =
        "Server=(localdb)\\MSSQLLocalDB;Database=HelpDeskSystemDb;Trusted_Connection=True;Encrypt=False";

    [Fact]
    public void Resolve_WithoutAnySetting_KeepsSqlServer()
    {
        var provider = DatabaseProvider.Resolve(BuildConfiguration(), SqlServerConnection);

        provider.Should().Be(DatabaseProvider.SqlServer);
    }

    [Fact]
    public void Resolve_WithPostgresSetting_ReturnsPostgres()
    {
        var configuration = BuildConfiguration(("Database:Provider", "Postgres"));

        var provider = DatabaseProvider.Resolve(configuration, "Host=localhost;Database=helpdesk");

        provider.Should().Be(DatabaseProvider.Postgres);
    }

    [Fact]
    public void Resolve_WithPostgresUrl_DetectsPostgres()
    {
        var provider = DatabaseProvider.Resolve(
            BuildConfiguration(),
            "postgres://helpdesk:secret@db.internal:5432/helpdesk");

        provider.Should().Be(DatabaseProvider.Postgres);
    }

    [Fact]
    public void Resolve_WithUnknownProvider_Throws()
    {
        var configuration = BuildConfiguration(("Database:Provider", "MySql"));

        var act = () => DatabaseProvider.Resolve(configuration, SqlServerConnection);

        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Normalize_ConvertsPostgresUrlToKeywordForm()
    {
        var normalized = DatabaseProvider.NormalizePostgresConnectionString(
            "postgres://helpdesk:p%40ssword@db.internal:5433/helpdesk?sslmode=require");

        var builder = new NpgsqlConnectionStringBuilder(normalized);

        builder.Host.Should().Be("db.internal");
        builder.Port.Should().Be(5433);
        builder.Database.Should().Be("helpdesk");
        builder.Username.Should().Be("helpdesk");
        builder.Password.Should().Be("p@ssword");
        builder.SslMode.Should().Be(SslMode.Require);
    }

    [Fact]
    public void Normalize_LeavesKeywordConnectionStringAlone()
    {
        const string connectionString = "Host=localhost;Port=5432;Database=helpdesk;Username=postgres";

        var normalized = DatabaseProvider.NormalizePostgresConnectionString(connectionString);

        normalized.Should().Be(connectionString);
    }

    [Fact]
    public void Normalize_WithoutConnectionString_Throws()
    {
        var act = () => DatabaseProvider.NormalizePostgresConnectionString(null);

        act.Should().Throw<InvalidOperationException>();
    }

    private static IConfiguration BuildConfiguration(params (string Key, string Value)[] values) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(values.Select(value =>
                new KeyValuePair<string, string?>(value.Key, value.Value)))
            .Build();
}
