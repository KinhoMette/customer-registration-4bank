using System.Text.RegularExpressions;
using CustomerRegistration.Api.Tests.Support;
using Npgsql;

namespace CustomerRegistration.Api.Tests.Unit;

// These tests never connect to a database.
public class TestDatabaseSettingsTests
{
    private const string FakeServer = "Host=localhost;Port=5432;Username=fake_owner;Password=fake-not-a-secret";

    [Fact]
    public void NewDatabaseName_HasPrefixAndHexGuid_AndIsUnique()
    {
        var a = TestDatabaseSettings.NewDatabaseName();
        var b = TestDatabaseSettings.NewDatabaseName();

        Assert.Matches(new Regex("^cr_test_[0-9a-f]{32}$"), a);
        Assert.NotEqual(a, b);
        Assert.True(a.Length <= 63);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void GetSkipReason_WhenVariableMissing_ReturnsReason(string? value)
    {
        Assert.Equal(TestDatabaseSettings.SkipReason, TestDatabaseSettings.GetSkipReason(value));
        Assert.Contains("CUSTOMER_REGISTRATION_TEST_DB", TestDatabaseSettings.SkipReason);
    }

    [Fact]
    public void GetSkipReason_WhenVariableSet_ReturnsNull()
    {
        Assert.Null(TestDatabaseSettings.GetSkipReason(FakeServer));
    }

    [Fact]
    public void BuildDatabaseConnectionString_SetsDatabase_AndKeepsOtherParts()
    {
        var result = new NpgsqlConnectionStringBuilder(
            TestDatabaseSettings.BuildDatabaseConnectionString(FakeServer, "cr_test_abc"));

        Assert.Equal("cr_test_abc", result.Database);
        Assert.Equal("localhost", result.Host);
        Assert.Equal(5432, result.Port);
        Assert.Equal("fake_owner", result.Username);
        Assert.Equal("fake-not-a-secret", result.Password);
    }

    [Fact]
    public void BuildMaintenanceConnectionString_UsesPostgresDatabase_WithoutPooling()
    {
        var result = new NpgsqlConnectionStringBuilder(TestDatabaseSettings.BuildMaintenanceConnectionString(FakeServer));

        Assert.Equal("postgres", result.Database);
        Assert.False(result.Pooling);
        Assert.Equal("fake_owner", result.Username);
    }

    [Fact]
    public void DatabaseFact_And_DatabaseTheory_SkipExactlyWhenVariableMissing()
    {
        var expected = TestDatabaseSettings.GetSkipReason(
            Environment.GetEnvironmentVariable(TestDatabaseSettings.EnvironmentVariable));

        Assert.Equal(expected, new DatabaseFactAttribute().Skip);
        Assert.Equal(expected, new DatabaseTheoryAttribute().Skip);
    }

    [Fact]
    public async Task TestDatabase_WhenVariableMissing_InitializesAndDisposesWithoutConnecting()
    {
        if (TestDatabaseSettings.GetServerConnectionString() is not null)
        {
            return; // Variable is set: this check is only for the no-database case.
        }

        var fixture = new TestDatabase();
        await fixture.InitializeAsync();

        Assert.False(fixture.IsConfigured);
        Assert.Throws<InvalidOperationException>(() => fixture.ConnectionString);
        await fixture.DisposeAsync();
    }
}
