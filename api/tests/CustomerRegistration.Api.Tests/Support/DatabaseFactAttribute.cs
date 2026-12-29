namespace CustomerRegistration.Api.Tests.Support;

// Use [DatabaseFact] / [DatabaseTheory] instead of [Fact] / [Theory] on tests that need PostgreSQL.
// When CUSTOMER_REGISTRATION_TEST_DB is not set, the test is reported as skipped, not failed.
// Pair it with IClassFixture<TestDatabase> (and TestApiFactory) to get a database per test class.

/// <summary>A <see cref="FactAttribute"/> that is skipped when the test database variable is missing.</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class DatabaseFactAttribute : FactAttribute
{
    public DatabaseFactAttribute()
    {
        Skip ??= TestDatabaseSettings.GetSkipReason();
    }
}

/// <summary>A <see cref="TheoryAttribute"/> that is skipped when the test database variable is missing.</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class DatabaseTheoryAttribute : TheoryAttribute
{
    public DatabaseTheoryAttribute()
    {
        Skip ??= TestDatabaseSettings.GetSkipReason();
    }
}
