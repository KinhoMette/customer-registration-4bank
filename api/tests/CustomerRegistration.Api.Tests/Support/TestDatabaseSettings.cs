using Npgsql;

namespace CustomerRegistration.Api.Tests.Support;

/// <summary>
/// Pure helper logic for the per-class test database. None of it opens a connection.
/// </summary>
public static class TestDatabaseSettings
{
    public const string EnvironmentVariable = "CUSTOMER_REGISTRATION_TEST_DB";

    public const string SkipReason = EnvironmentVariable + " is not set; test needs PostgreSQL";

    public const string DatabaseNamePrefix = "cr_test_";

    /// <summary>The server connection string (owner role, no database), or null when not set.</summary>
    public static string? GetServerConnectionString() => Normalize(Environment.GetEnvironmentVariable(EnvironmentVariable));

    /// <summary>Skip reason for the current environment, or null when the variable is set.</summary>
    public static string? GetSkipReason() => GetSkipReason(Environment.GetEnvironmentVariable(EnvironmentVariable));

    public static string? GetSkipReason(string? variableValue) => Normalize(variableValue) is null ? SkipReason : null;

    /// <summary>"cr_test_" followed by 32 lowercase hex characters (41 characters, under the 63 limit).</summary>
    public static string NewDatabaseName() => DatabaseNamePrefix + Guid.NewGuid().ToString("N");

    /// <summary>Same server and credentials as <paramref name="serverConnectionString"/>, pointed at one database.</summary>
    public static string BuildDatabaseConnectionString(string serverConnectionString, string databaseName)
    {
        var builder = new NpgsqlConnectionStringBuilder(serverConnectionString) { Database = databaseName };
        return builder.ConnectionString;
    }

    /// <summary>The server connection string pointed at the maintenance database used for CREATE/DROP DATABASE.</summary>
    public static string BuildMaintenanceConnectionString(string serverConnectionString)
    {
        var builder = new NpgsqlConnectionStringBuilder(serverConnectionString) { Database = "postgres", Pooling = false };
        return builder.ConnectionString;
    }

    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;
}
