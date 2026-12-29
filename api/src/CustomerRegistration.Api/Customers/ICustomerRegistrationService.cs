namespace CustomerRegistration.Api.Customers;

/// <summary>
/// Stores a validated, normalized registration. Implemented in task 8.1 part B (persistence).
/// The endpoint resolves it only after validation passes, so a missing registration fails with a
/// generic 500 and never reaches the database.
/// </summary>
public interface ICustomerRegistrationService
{
    Task<RegistrationResult> RegisterAsync(
        CreateCustomerRequest normalizedRequest, ConnectionInfo connection, CancellationToken cancellationToken);
}

/// <summary>Outcome of a registration attempt.</summary>
public abstract record RegistrationResult
{
    private RegistrationResult() { }

    /// <summary>The customer was stored.</summary>
    public sealed record Created(CustomerResponse Customer) : RegistrationResult;

    /// <summary>The SSN is already registered. Nothing was stored.</summary>
    public sealed record Duplicate : RegistrationResult;
}
