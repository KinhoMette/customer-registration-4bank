using CustomerRegistration.Api.Domain.Common;
using CustomerRegistration.Api.Domain.Customers;

namespace CustomerRegistration.Api.Domain.Customers.ValueObjects;

/// <summary>
/// Residential address and start date (R5, Q12, Q15, D3, D6). Create expects trimmed strings. Null and
/// empty both count as missing for required fields. An empty unit is rejected (D6). Errors never hold the
/// submitted value.
/// </summary>
public sealed record Address
{
    public const int StreetMaxLength = 100;
    public const int CityMaxLength = 60;
    public const int UnitMaxLength = 30;

    private Address(string street, string? unit, string city, string state, string zip, DateOnly livingSince)
    {
        Street = street;
        Unit = unit;
        City = city;
        State = state;
        Zip = zip;
        LivingSince = livingSince;
    }

    public string Street { get; }
    public string? Unit { get; }
    public string City { get; }
    public string State { get; }
    public string Zip { get; }
    public DateOnly LivingSince { get; }

    /// <param name="dateOfBirth">
    /// The submitted date of birth, used only for the "not before birth" rule. It may be null or invalid,
    /// because the date of birth reports its own errors.
    /// </param>
    public static DomainResult<Address> Create(
        string? street, string? unit, string? city, string? state, string? zip,
        DateOnly? livingSince, DateOnly? dateOfBirth, DateOnly today)
    {
        var errors = new List<DomainError>();

        ValidateText("address.street", street, required: true, StreetMaxLength, errors);
        ValidateText("address.unit", unit, required: false, UnitMaxLength, errors);
        ValidateText("address.city", city, required: true, CityMaxLength, errors);
        errors.AddRange(UsState.Create("address.state", state).Errors);
        errors.AddRange(ZipCode.Create("address.zip", zip).Errors);
        ValidateLivingSince(livingSince, dateOfBirth, today, errors);

        return DomainResult<Address>.From(
            errors, () => new Address(street!, unit, city!, state!, zip!, livingSince!.Value));
    }

    public override string ToString() =>
        $"{Street}{(Unit is null ? "" : ", " + Unit)}, {City}, {State} {Zip}";

    private static void ValidateText(
        string field, string? value, bool required, int maxLength, List<DomainError> errors)
    {
        if (value is null)
        {
            if (required) errors.Add(new DomainError(field, CustomerErrorCodes.FieldRequired));
            return;
        }

        if (value.Length == 0)
        {
            errors.Add(new DomainError(field, required ? CustomerErrorCodes.FieldRequired : CustomerErrorCodes.StringEmpty));
            return;
        }

        // Only control characters are rejected. A wider character set is pending (test plan G14).
        if (value.Any(char.IsControl))
        {
            errors.Add(new DomainError(field, CustomerErrorCodes.StringInvalidCharacters));
            return;
        }

        if (value.Length > maxLength) errors.Add(new DomainError(field, CustomerErrorCodes.StringTooLong));
    }

    // Future is rejected. A date equal to today is accepted. A date before the date of birth is rejected,
    // and equal to the date of birth is accepted (inferred from "before"). Without a date of birth the
    // birth check is skipped, because the date of birth reports its own error.
    private static void ValidateLivingSince(
        DateOnly? livingSince, DateOnly? dateOfBirth, DateOnly today, List<DomainError> errors)
    {
        const string field = "address.livingSince";

        if (livingSince is null)
        {
            errors.Add(new DomainError(field, CustomerErrorCodes.FieldRequired));
            return;
        }

        if (livingSince.Value > today)
        {
            errors.Add(new DomainError(field, CustomerErrorCodes.DateInFuture));
        }
        else if (dateOfBirth is not null && livingSince.Value < dateOfBirth.Value)
        {
            errors.Add(new DomainError(field, CustomerErrorCodes.DateBeforeBirth));
        }
    }
}
