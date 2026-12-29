using System.Net;
using CustomerRegistration.Api.Data;
using CustomerRegistration.Api.Security;

namespace CustomerRegistration.Api.Customers;

// Pure mapping between the validated request, the stored entities, and the masked response.
// No database access, so it is tested without PostgreSQL.
public static class CustomerMapper
{
    public const string ConsentType = "CREDIT_INQUIRY";
    public const string ConsentVersion = "consent-v0-placeholder"; // decision D13
    public const int UserAgentMaxLength = 256;

    /// <summary>Builds the customer and its consent record. Expects a normalized and validated request.</summary>
    public static Customer ToCustomer(
        CreateCustomerRequest request, ISsnHasher hasher, ISensitiveDataProtector protector,
        IPAddress remoteIp, string? userAgent, DateTime nowUtc)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(remoteIp);

        var ssn = request.Ssn!;
        var idNumber = request.GovernmentId!.Number!;
        var name = request.Name!;
        var address = request.Address!;
        var housing = request.Housing!;
        var employment = request.Employment!;
        var id = request.GovernmentId!;

        var customerId = Guid.NewGuid();
        return new Customer
        {
            Id = customerId,
            CreatedAtUtc = nowUtc,
            GivenName = name.GivenName!,
            MiddleName = name.MiddleName,
            FamilyName = name.FamilyName!,
            Suffix = name.Suffix,
            DateOfBirth = request.DateOfBirth!.Value,
            SsnEncrypted = protector.Protect(ssn),
            SsnLast4 = Last4(ssn),
            SsnHmac = hasher.Hash(ssn),
            Email = request.Email!,
            PhoneE164 = request.Phone!,
            Street = address.Street!,
            Unit = address.Unit,
            City = address.City!,
            State = address.State!,
            Zip = address.Zip!,
            AddressStartDate = address.LivingSince!.Value,
            HousingStatus = housing.Status!.Value,
            MonthlyHousingPayment = housing.MonthlyPayment,
            EmploymentStatus = employment.Status!.Value,
            EmployerName = employment.EmployerName,
            JobTitle = employment.JobTitle,
            EmploymentStartDate = employment.StartDate,
            GrossAnnualIncome = request.GrossAnnualIncome!.Value,
            IdType = id.Type!.Value,
            IdIssuingAuthority = id.IssuingAuthority!,
            IdExpirationDate = id.ExpirationDate!.Value,
            IdNumberEncrypted = protector.Protect(idNumber),
            IdNumberLast4 = Last4(idNumber),
            ConsentRecords =
            [
                new ConsentRecord
                {
                    Id = Guid.NewGuid(),
                    CustomerId = customerId,
                    ConsentType = ConsentType,
                    ConsentVersion = ConsentVersion,
                    AcceptedAtUtc = nowUtc,
                    IpAddress = NormalizeIp(remoteIp),
                    UserAgent = TruncateUserAgent(userAgent),
                },
            ],
        };
    }

    /// <summary>Masked response: last 4 of the SSN only. No ID number, consent, hash, or ciphertext.</summary>
    public static CustomerResponse ToResponse(Customer customer)
    {
        ArgumentNullException.ThrowIfNull(customer);
        return new CustomerResponse(
            customer.Id,
            new DateTimeOffset(DateTime.SpecifyKind(customer.CreatedAtUtc, DateTimeKind.Utc)),
            new PersonName(customer.GivenName, customer.MiddleName, customer.FamilyName, customer.Suffix),
            customer.DateOfBirth,
            customer.SsnLast4,
            customer.Email,
            customer.PhoneE164,
            new AddressRequest(
                customer.Street, customer.Unit, customer.City, customer.State, customer.Zip, customer.AddressStartDate),
            new HousingRequest(customer.HousingStatus, customer.MonthlyHousingPayment),
            new EmploymentRequest(
                customer.EmploymentStatus, customer.EmployerName, customer.JobTitle, customer.EmploymentStartDate),
            customer.GrossAnnualIncome,
            new GovernmentIdResponse(customer.IdType, customer.IdIssuingAuthority, customer.IdExpirationDate));
    }

    public static string Last4(string value) => value.Length <= 4 ? value : value[^4..];

    // An IPv4 client on a dual-stack socket arrives as ::ffff:a.b.c.d. Store it as plain IPv4.
    public static IPAddress NormalizeIp(IPAddress ip) => ip.IsIPv4MappedToIPv6 ? ip.MapToIPv4() : ip;

    public static string? TruncateUserAgent(string? userAgent)
    {
        if (string.IsNullOrWhiteSpace(userAgent)) return null;
        var value = userAgent.Trim();
        if (value.Length <= UserAgentMaxLength) return value;

        var length = UserAgentMaxLength;
        if (char.IsHighSurrogate(value[length - 1])) length--; // do not split a surrogate pair
        return value[..length];
    }
}
