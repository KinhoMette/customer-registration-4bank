namespace CustomerRegistration.Api.Domain;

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

/// <summary>
/// Aggregate root. The only way to get a Customer is <see cref="Register"/>, which runs every value-object
/// factory and returns either all field errors together or a valid Customer, so an invalid Customer cannot
/// exist. The consent record is created inside the aggregate.
/// SSN and ID number are held as plain values in memory. The SSN HMAC and the ciphertexts are not part of
/// the aggregate: the application layer computes them through its ports and the infrastructure layer maps
/// them to storage (tasks 17.3 and 17.4).
/// </summary>
public sealed class Customer
{
    private readonly List<ConsentRecord> _consentRecords = [];

    private Customer() { }

    public Guid Id { get; private init; }
    public DateTime CreatedAtUtc { get; private init; }
    public PersonName Name { get; private init; } = null!;
    public DateOfBirth DateOfBirth { get; private init; } = null!;
    public Ssn Ssn { get; private init; } = null!;
    public Email Email { get; private init; } = null!;
    public PhoneNumber Phone { get; private init; } = null!;
    public Address Address { get; private init; } = null!;
    public Housing Housing { get; private init; } = null!;
    public Employment Employment { get; private init; } = null!;
    public Money GrossAnnualIncome { get; private init; } = null!;
    public GovernmentId GovernmentId { get; private init; } = null!;
    public IReadOnlyList<ConsentRecord> ConsentRecords => _consentRecords;

    /// <param name="today">UTC date of the clock, used by every date rule.</param>
    /// <param name="nowUtc">Creation and consent acceptance time.</param>
    /// <param name="ipAddress">Consent IP, read from the socket by the caller.</param>
    /// <param name="userAgent">Consent user agent, already truncated by the caller. May be null.</param>
    public static DomainResult<Customer> Register(
        CustomerRegistrationData data, DateOnly today, DateTime nowUtc, string ipAddress, string? userAgent)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentException.ThrowIfNullOrWhiteSpace(ipAddress);

        // Section order is the error order: identity, contact, address, housing/employment/income,
        // government ID, consent. Every section always runs, so all errors are returned together.
        var errors = new List<FieldError>();

        var name = Collect(PersonName.Create(
            data.Name.GivenName, data.Name.MiddleName, data.Name.FamilyName, data.Name.Suffix), errors);
        var dateOfBirth = Collect(DateOfBirth.Create(data.DateOfBirth, today), errors);
        var ssn = Collect(Ssn.Create(data.Ssn), errors);

        var email = Collect(Email.Create(data.Email), errors);
        var phone = Collect(PhoneNumber.Create(data.Phone), errors);

        var address = Collect(Address.Create(
            data.Address.Street, data.Address.Unit, data.Address.City, data.Address.State, data.Address.Zip,
            data.Address.LivingSince, data.DateOfBirth, today), errors);

        var housing = Collect(Housing.Create(data.Housing.Status, data.Housing.MonthlyPayment), errors);
        var employment = Collect(Employment.Create(
            data.Employment.Status, data.Employment.EmployerName, data.Employment.JobTitle,
            data.Employment.StartDate, data.DateOfBirth, today), errors);
        var income = Collect(Money.CreateGrossAnnualIncome(data.GrossAnnualIncome), errors);

        var governmentId = Collect(GovernmentId.Create(
            data.GovernmentId.Type, data.GovernmentId.Number, data.GovernmentId.IssuingAuthority,
            data.GovernmentId.ExpirationDate, today), errors);

        Collect(Consent.Accept(data.CreditInquiryConsent), errors);

        if (errors.Count > 0) return DomainResult<Customer>.Failure(errors);

        var id = Guid.NewGuid();
        var customer = new Customer
        {
            Id = id,
            CreatedAtUtc = nowUtc,
            Name = name!,
            DateOfBirth = dateOfBirth!,
            Ssn = ssn!,
            Email = email!,
            Phone = phone!,
            Address = address!,
            Housing = housing!,
            Employment = employment!,
            GrossAnnualIncome = income!,
            GovernmentId = governmentId!,
        };
        customer._consentRecords.Add(new ConsentRecord(Guid.NewGuid(), id, nowUtc, ipAddress, userAgent));
        return DomainResult<Customer>.Success(customer);
    }

    private static T? Collect<T>(DomainResult<T> result, List<FieldError> errors)
    {
        if (result.IsSuccess) return result.Value;
        errors.AddRange(result.Errors);
        return default;
    }
}
