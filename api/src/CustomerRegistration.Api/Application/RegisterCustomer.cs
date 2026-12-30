using System.Net;
using CustomerRegistration.Api.Domain.Common;
using CustomerRegistration.Api.Domain.Customers;
using CustomerRegistration.Api.Domain.Customers.ValueObjects;

namespace CustomerRegistration.Api.Application;

/// <param name="Data">Normalized registration data.</param>
/// <param name="ClientIp">Client address read from the socket by the caller.</param>
/// <param name="UserAgent">Raw user agent header value. May be null. Truncated by the use case.</param>
public sealed record RegisterCustomerCommand(CustomerRegistrationData Data, IPAddress ClientIp, string? UserAgent);

public enum RegisterCustomerStatus
{
    Created,
    ValidationFailed,
    Duplicate,
}

public sealed class RegisterCustomerResult
{
    private RegisterCustomerResult(
        RegisterCustomerStatus status, CustomerView? customer, IReadOnlyList<DomainError> errors)
    {
        Status = status;
        Customer = customer;
        Errors = errors;
    }

    public RegisterCustomerStatus Status { get; }

    /// <summary>Set only when <see cref="Status"/> is <see cref="RegisterCustomerStatus.Created"/>.</summary>
    public CustomerView? Customer { get; }

    /// <summary>All field errors, in section order. Empty unless validation failed.</summary>
    public IReadOnlyList<DomainError> Errors { get; }

    public static RegisterCustomerResult Created(CustomerView customer) =>
        new(RegisterCustomerStatus.Created, customer, []);

    public static RegisterCustomerResult Invalid(IReadOnlyList<DomainError> errors) =>
        new(RegisterCustomerStatus.ValidationFailed, null, errors);

    public static RegisterCustomerResult Duplicate() => new(RegisterCustomerStatus.Duplicate, null, []);
}

/// <summary>
/// Registers a customer. Validation comes first (the aggregate returns all errors together). Only valid data is
/// hashed, encrypted, and stored, so a duplicate can only be reported for a valid request (D5).
/// </summary>
public sealed class RegisterCustomer(
    ICustomerRepository repository, ISsnHasher hasher, ISensitiveDataProtector protector, TimeProvider clock)
{
    public const int UserAgentMaxLength = 256;

    public async Task<RegisterCustomerResult> ExecuteAsync(
        RegisterCustomerCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var nowUtc = clock.GetUtcNow().UtcDateTime;
        var today = DateOnly.FromDateTime(nowUtc);

        var registration = Customer.Register(
            command.Data, today, nowUtc, FormatIp(command.ClientIp), TruncateUserAgent(command.UserAgent));
        if (!registration.IsSuccess) return RegisterCustomerResult.Invalid(registration.Errors);

        var customer = registration.Value;
        var protectedData = new ProtectedCustomerData(
            hasher.Hash(customer.Ssn.Value),
            protector.Protect(customer.Ssn.Value),
            protector.Protect(customer.GovernmentId.Number));

        var outcome = await repository.AddAsync(customer, protectedData, cancellationToken);
        return outcome == AddCustomerOutcome.Duplicate
            ? RegisterCustomerResult.Duplicate()
            : RegisterCustomerResult.Created(CustomerView.From(customer));
    }

    // An IPv4 client on a dual-stack socket arrives as ::ffff:a.b.c.d. Store it as plain IPv4.
    private static string FormatIp(IPAddress ip)
    {
        ArgumentNullException.ThrowIfNull(ip);
        return (ip.IsIPv4MappedToIPv6 ? ip.MapToIPv4() : ip).ToString();
    }

    private static string? TruncateUserAgent(string? userAgent)
    {
        if (string.IsNullOrWhiteSpace(userAgent)) return null;
        var value = userAgent.Trim();
        if (value.Length <= UserAgentMaxLength) return value;

        var length = UserAgentMaxLength;
        if (char.IsHighSurrogate(value[length - 1])) length--; // do not split a surrogate pair
        return value[..length];
    }
}
