using System.Net;
using CustomerRegistration.Api.Customers;

namespace CustomerRegistration.Api.Data;

// Persistence shape of a customer. Sensitive values are stored only as ciphertext, a keyed hash, or last 4 characters.
public class Customer
{
    public Guid Id { get; set; }
    public DateTime CreatedAtUtc { get; set; }

    public required string GivenName { get; set; }
    public string? MiddleName { get; set; }
    public required string FamilyName { get; set; }
    public string? Suffix { get; set; }
    public DateOnly DateOfBirth { get; set; }

    public required byte[] SsnEncrypted { get; set; }
    public required string SsnLast4 { get; set; }
    public required byte[] SsnHmac { get; set; }

    public required string Email { get; set; }
    public required string PhoneE164 { get; set; }

    public required string Street { get; set; }
    public string? Unit { get; set; }
    public required string City { get; set; }
    public required string State { get; set; }
    public required string Zip { get; set; }
    public DateOnly AddressStartDate { get; set; }

    public HousingStatus HousingStatus { get; set; }
    public decimal? MonthlyHousingPayment { get; set; }

    public EmploymentStatus EmploymentStatus { get; set; }
    public string? EmployerName { get; set; }
    public string? JobTitle { get; set; }
    public DateOnly? EmploymentStartDate { get; set; }
    public decimal GrossAnnualIncome { get; set; }

    public GovernmentIdType IdType { get; set; }
    public required string IdIssuingAuthority { get; set; }
    public DateOnly IdExpirationDate { get; set; }
    public required byte[] IdNumberEncrypted { get; set; }
    public required string IdNumberLast4 { get; set; }

    public List<ConsentRecord> ConsentRecords { get; set; } = [];
}

// Append-only consent evidence. No update or delete code path exists.
public class ConsentRecord
{
    public Guid Id { get; set; }
    public Guid CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public required string ConsentType { get; set; }
    public required string ConsentVersion { get; set; }
    public DateTime AcceptedAtUtc { get; set; }
    public required IPAddress IpAddress { get; set; }
    public string? UserAgent { get; set; }
}
