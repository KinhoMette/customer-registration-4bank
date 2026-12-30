namespace CustomerRegistration.Api.Domain.Customers;

/// <summary>Plain input for <see cref="Customer.Register"/>. Already normalized, nullable so missing values become errors.</summary>
public sealed record CustomerRegistrationData(
    NameData Name,
    DateOnly? DateOfBirth,
    string? Ssn,
    string? Email,
    string? Phone,
    AddressData Address,
    HousingData Housing,
    EmploymentData Employment,
    decimal? GrossAnnualIncome,
    GovernmentIdData GovernmentId,
    bool? CreditInquiryConsent);

public sealed record NameData(string? GivenName, string? MiddleName, string? FamilyName, string? Suffix);

public sealed record AddressData(
    string? Street, string? Unit, string? City, string? State, string? Zip, DateOnly? LivingSince);

public sealed record HousingData(HousingStatus? Status, decimal? MonthlyPayment);

public sealed record EmploymentData(
    EmploymentStatus? Status, string? EmployerName, string? JobTitle, DateOnly? StartDate);

public sealed record GovernmentIdData(
    GovernmentIdType? Type, string? Number, string? IssuingAuthority, DateOnly? ExpirationDate);
