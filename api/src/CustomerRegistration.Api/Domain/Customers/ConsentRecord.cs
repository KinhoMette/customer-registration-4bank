
namespace CustomerRegistration.Api.Domain.Customers;

/// <summary>
/// Proof that the customer accepted the credit inquiry consent. It is created only inside the Customer
/// aggregate. The IP address is a plain string chosen by the caller (the application layer reads it from
/// the socket). The user agent is truncated by the caller.
/// </summary>
public sealed class ConsentRecord
{
    public const string CreditInquiryType = "CREDIT_INQUIRY";
    public const string PlaceholderVersion = "consent-v0-placeholder"; // decision D13

    internal ConsentRecord(Guid id, Guid customerId, DateTime acceptedAtUtc, string ipAddress, string? userAgent)
    {
        Id = id;
        CustomerId = customerId;
        ConsentType = CreditInquiryType;
        ConsentVersion = PlaceholderVersion;
        AcceptedAtUtc = acceptedAtUtc;
        IpAddress = ipAddress;
        UserAgent = userAgent;
    }

    public Guid Id { get; }
    public Guid CustomerId { get; }
    public string ConsentType { get; }
    public string ConsentVersion { get; }
    public DateTime AcceptedAtUtc { get; }
    public string IpAddress { get; }
    public string? UserAgent { get; }
}
