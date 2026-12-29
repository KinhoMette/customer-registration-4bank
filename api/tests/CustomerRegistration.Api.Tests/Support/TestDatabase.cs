using CustomerRegistration.Api.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace CustomerRegistration.Api.Tests.Support;

/// <summary>
/// xUnit class fixture: one new PostgreSQL database per test class.
/// Creates the database, applies the EF migrations, and force-drops it at the end.
/// Does nothing when CUSTOMER_REGISTRATION_TEST_DB is not set (tests are skipped by [DatabaseFact]).
/// The connection string is never logged or put in exception messages.
/// </summary>
public sealed class TestDatabase : IAsyncLifetime
{
    private string? _serverConnectionString;

    public string DatabaseName { get; } = TestDatabaseSettings.NewDatabaseName();

    public bool IsConfigured => _serverConnectionString is not null;

    /// <summary>Connection string of this class's database. Throws when the variable is not set.</summary>
    public string ConnectionString =>
        _serverConnectionString is null
            ? throw new InvalidOperationException(TestDatabaseSettings.SkipReason)
            : TestDatabaseSettings.BuildDatabaseConnectionString(_serverConnectionString, DatabaseName);

    public async Task InitializeAsync()
    {
        _serverConnectionString = TestDatabaseSettings.GetServerConnectionString();
        if (_serverConnectionString is null)
        {
            return;
        }

        await ExecuteOnServerAsync($"CREATE DATABASE {Quote(DatabaseName)}");

        var options = new DbContextOptionsBuilder<CustomerDbContext>().UseNpgsql(ConnectionString).Options;
        await using var context = new CustomerDbContext(options);
        await context.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        if (_serverConnectionString is null)
        {
            return;
        }

        // Release pooled connections to this database, then drop it and any remaining sessions (PostgreSQL 13+).
        NpgsqlConnection.ClearAllPools();
        await ExecuteOnServerAsync($"DROP DATABASE IF EXISTS {Quote(DatabaseName)} WITH (FORCE)");
    }

    private async Task ExecuteOnServerAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(TestDatabaseSettings.BuildMaintenanceConnectionString(_serverConnectionString!));
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    private static string Quote(string identifier) => new NpgsqlCommandBuilder().QuoteIdentifier(identifier);
}
