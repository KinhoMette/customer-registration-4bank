namespace CustomerRegistration.Api.Customers;

// Response model matches docs/api/openapi.yaml. It never carries the full SSN, the ID number,
// the consent record, hashes, or ciphertext.

public sealed record GovernmentIdResponse(GovernmentIdType Type, string IssuingAuthority, DateOnly ExpirationDate);

public sealed record CustomerResponse(
    Guid Id,
    DateTimeOffset CreatedAtUtc,
    PersonName Name,
    DateOnly DateOfBirth,
    string SsnLast4,
    string Email,
    string Phone,
    AddressRequest Address,
    HousingRequest Housing,
    EmploymentRequest Employment,
    decimal GrossAnnualIncome,
    GovernmentIdResponse GovernmentId);
