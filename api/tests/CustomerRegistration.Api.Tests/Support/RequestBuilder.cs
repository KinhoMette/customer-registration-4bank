using CustomerRegistration.Api.Customers;

namespace CustomerRegistration.Api.Tests.Support;

/// <summary>Fixed clock for deterministic date tests.</summary>
public sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => utcNow;
}

/// <summary>
/// Builds a fully valid, fictitious request. Tests override one part at a time with the With methods.
/// Later validation sections extend this class.
/// </summary>
public static class RequestBuilder
{
    /// <summary>Test plan clock "T": 2025-06-15 00:00 UTC.</summary>
    public static readonly DateTimeOffset ClockT = new(2025, 6, 15, 0, 0, 0, TimeSpan.Zero);

    public static readonly DateOnly TodayT = new(2025, 6, 15);

    /// <summary>Fictitious SSN from the reserved advertising range. Not a real person's number.</summary>
    public const string ValidSsn = "987-65-4321";

    public static CreateCustomerRequest Valid() => new(
        Name: new PersonName("Michael", "Robert", "Davis", null),
        DateOfBirth: new DateOnly(1988, 5, 22),
        Ssn: ValidSsn,
        Email: "michael.davis@example.com",
        Phone: "+15125550198",
        Address: new AddressRequest("412 W 4th St", "Apt 12", "Austin", "TX", "78701", new DateOnly(2022, 1, 1)),
        Housing: new HousingRequest(HousingStatus.RENT, 1850.00m),
        Employment: new EmploymentRequest(
            EmploymentStatus.EMPLOYED_FULL_TIME, "Example Corp", "Senior Systems Analyst", new DateOnly(2021, 6, 1)),
        GrossAnnualIncome: 115000.00m,
        GovernmentId: new GovernmentIdRequest(
            GovernmentIdType.DRIVERS_LICENSE, "00000000", "TX", new DateOnly(2029, 5, 31)),
        CreditInquiryConsent: true);

    public static CreateCustomerRequest WithName(
        this CreateCustomerRequest request,
        string? givenName = "Michael", string? middleName = null, string? familyName = "Davis", string? suffix = null) =>
        request with { Name = new PersonName(givenName, middleName, familyName, suffix) };

    public static CreateCustomerRequest WithGivenName(this CreateCustomerRequest request, string? value) =>
        request.WithName(givenName: value);

    public static CreateCustomerRequest WithMiddleName(this CreateCustomerRequest request, string? value) =>
        request.WithName(middleName: value);

    public static CreateCustomerRequest WithFamilyName(this CreateCustomerRequest request, string? value) =>
        request.WithName(familyName: value);

    public static CreateCustomerRequest WithSuffix(this CreateCustomerRequest request, string? value) =>
        request.WithName(suffix: value);

    public static CreateCustomerRequest WithDateOfBirth(this CreateCustomerRequest request, DateOnly? value) =>
        request with { DateOfBirth = value };

    public static CreateCustomerRequest WithSsn(this CreateCustomerRequest request, string? value) =>
        request with { Ssn = value };

    public static CreateCustomerRequest WithEmail(this CreateCustomerRequest request, string? value) =>
        request with { Email = value };

    public static CreateCustomerRequest WithPhone(this CreateCustomerRequest request, string? value) =>
        request with { Phone = value };

    public static CreateCustomerRequest WithAddress(this CreateCustomerRequest request, AddressRequest? value) =>
        request with { Address = value };

    public static CreateCustomerRequest WithStreet(this CreateCustomerRequest request, string? value) =>
        request.WithAddress(request.Address! with { Street = value });

    public static CreateCustomerRequest WithUnit(this CreateCustomerRequest request, string? value) =>
        request.WithAddress(request.Address! with { Unit = value });

    public static CreateCustomerRequest WithCity(this CreateCustomerRequest request, string? value) =>
        request.WithAddress(request.Address! with { City = value });

    public static CreateCustomerRequest WithState(this CreateCustomerRequest request, string? value) =>
        request.WithAddress(request.Address! with { State = value });

    public static CreateCustomerRequest WithZip(this CreateCustomerRequest request, string? value) =>
        request.WithAddress(request.Address! with { Zip = value });

    public static CreateCustomerRequest WithLivingSince(this CreateCustomerRequest request, DateOnly? value) =>
        request.WithAddress(request.Address! with { LivingSince = value });

    public static CreateCustomerRequest WithHousing(this CreateCustomerRequest request, HousingRequest? value) =>
        request with { Housing = value };

    public static CreateCustomerRequest WithHousing(
        this CreateCustomerRequest request, HousingStatus? status, decimal? monthlyPayment) =>
        request with { Housing = new HousingRequest(status, monthlyPayment) };

    public static CreateCustomerRequest WithEmployment(this CreateCustomerRequest request, EmploymentRequest? value) =>
        request with { Employment = value };

    public static CreateCustomerRequest WithEmployment(
        this CreateCustomerRequest request, EmploymentStatus? status,
        string? employerName = null, string? jobTitle = null, DateOnly? startDate = null) =>
        request with { Employment = new EmploymentRequest(status, employerName, jobTitle, startDate) };

    public static CreateCustomerRequest WithEmployerName(this CreateCustomerRequest request, string? value) =>
        request.WithEmployment(request.Employment! with { EmployerName = value });

    public static CreateCustomerRequest WithJobTitle(this CreateCustomerRequest request, string? value) =>
        request.WithEmployment(request.Employment! with { JobTitle = value });

    public static CreateCustomerRequest WithEmploymentStartDate(this CreateCustomerRequest request, DateOnly? value) =>
        request.WithEmployment(request.Employment! with { StartDate = value });

    public static CreateCustomerRequest WithGovernmentId(this CreateCustomerRequest request, GovernmentIdRequest? value) =>
        request with { GovernmentId = value };

    public static CreateCustomerRequest WithIdType(this CreateCustomerRequest request, GovernmentIdType? value) =>
        request.WithGovernmentId(request.GovernmentId! with { Type = value });

    public static CreateCustomerRequest WithIdNumber(this CreateCustomerRequest request, string? value) =>
        request.WithGovernmentId(request.GovernmentId! with { Number = value });

    public static CreateCustomerRequest WithIdAuthority(this CreateCustomerRequest request, string? value) =>
        request.WithGovernmentId(request.GovernmentId! with { IssuingAuthority = value });

    public static CreateCustomerRequest WithIdExpiration(this CreateCustomerRequest request, DateOnly? value) =>
        request.WithGovernmentId(request.GovernmentId! with { ExpirationDate = value });

    public static CreateCustomerRequest WithConsent(this CreateCustomerRequest request, bool? value) =>
        request with { CreditInquiryConsent = value };

    public static CreateCustomerRequest WithGrossAnnualIncome(this CreateCustomerRequest request, decimal? value) =>
        request with { GrossAnnualIncome = value };
}
