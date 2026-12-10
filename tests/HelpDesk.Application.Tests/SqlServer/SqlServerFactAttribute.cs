namespace HelpDesk.Application.Tests.SqlServer;

/// <summary>
/// A fact that runs only when a SQL Server is configured. Without one the test is reported as
/// skipped rather than failed, so <c>dotnet test</c> still works on a machine that has no server.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class SqlServerFactAttribute : FactAttribute
{
    public SqlServerFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(SqlServerDatabase.ConnectionString))
        {
            Skip = "No SQL Server configured. Set HELPDESK_TEST_SQL to run the SQL Server tests.";
        }
    }
}
