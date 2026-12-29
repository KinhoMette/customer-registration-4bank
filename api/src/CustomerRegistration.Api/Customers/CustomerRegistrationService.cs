using CustomerRegistration.Api.Data;
using CustomerRegistration.Api.Security;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace CustomerRegistration.Api.Customers;

// Persists a validated registration. One SaveChanges call writes the customer and its consent
// record in a single transaction. Nothing submitted is logged here: unexpected exceptions
// propagate to the generic 500 handler, which logs only the exception type and trace id.
public sealed class CustomerRegistrationService(
    CustomerDbContext db,
    ISsnHasher hasher,
    ISensitiveDataProtector protector,
    IHttpContextAccessor httpContextAccessor,
    TimeProvider timeProvider) : ICustomerRegistrationService
{
    public const string SsnUniqueConstraint = "ux_customers_ssn_hmac";

    public async Task<RegistrationResult> RegisterAsync(
        CreateCustomerRequest normalizedRequest, ConnectionInfo connection, CancellationToken cancellationToken)
    {
        // The consent IP comes only from the socket. Forwarded headers and client values are ignored.
        var remoteIp = connection.RemoteIpAddress
            ?? throw new InvalidOperationException("Remote IP address is not available.");
        var userAgent = httpContextAccessor.HttpContext?.Request.Headers.UserAgent.ToString();

        var customer = CustomerMapper.ToCustomer(
            normalizedRequest, hasher, protector, remoteIp, userAgent, timeProvider.GetUtcNow().UtcDateTime);

        db.Customers.Add(customer);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsSsnDuplicate(ex))
        {
            return new RegistrationResult.Duplicate();
        }

        return new RegistrationResult.Created(CustomerMapper.ToResponse(customer));
    }

    public static bool IsSsnDuplicate(Exception exception) =>
        exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: SsnUniqueConstraint,
        };
}
