namespace CustomerRegistration.Api.Domain;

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

    /// <summary>The 50 states and DC. Territories and military codes are out of scope (Q12).</summary>
    public static readonly IReadOnlySet<string> StateCodes = new HashSet<string>(StringComparer.Ordinal)
    {
        "AL", "AK", "AZ", "AR", "CA", "CO", "CT", "DE", "DC", "FL", "GA", "HI", "ID", "IL", "IN", "IA", "KS",
        "KY", "LA", "ME", "MD", "MA", "MI", "MN", "MS", "MO", "MT", "NE", "NV", "NH", "NJ", "NM", "NY", "NC",
        "ND", "OH", "OK", "OR", "PA", "RI", "SC", "SD", "TN", "TX", "UT", "VT", "VA", "WA", "WV", "WI", "WY",
    };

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
        var errors = new List<FieldError>();

        ValidateText("address.street", street, required: true, StreetMaxLength, errors);
        ValidateText("address.unit", unit, required: false, UnitMaxLength, errors);
        ValidateText("address.city", city, required: true, CityMaxLength, errors);
        ValidateState(state, errors);
        ValidateZip(zip, errors);
        ValidateLivingSince(livingSince, dateOfBirth, today, errors);

        return DomainResult<Address>.From(
            errors, () => new Address(street!, unit, city!, state!, zip!, livingSince!.Value));
    }

    private static void ValidateText(
        string field, string? value, bool required, int maxLength, List<FieldError> errors)
    {
        if (value is null)
        {
            if (required) errors.Add(new FieldError(field, ErrorCodes.FieldRequired));
            return;
        }

        if (value.Length == 0)
        {
            errors.Add(new FieldError(field, required ? ErrorCodes.FieldRequired : ErrorCodes.StringEmpty));
            return;
        }

        // Only control characters are rejected. A wider character set is pending (test plan G14).
        if (value.Any(char.IsControl))
        {
            errors.Add(new FieldError(field, ErrorCodes.StringInvalidCharacters));
            return;
        }

        if (value.Length > maxLength) errors.Add(new FieldError(field, ErrorCodes.StringTooLong));
    }

    private static void ValidateState(string? state, List<FieldError> errors)
    {
        const string field = "address.state";

        if (string.IsNullOrEmpty(state))
        {
            errors.Add(new FieldError(field, ErrorCodes.FieldRequired));
            return;
        }

        if (!StateCodes.Contains(state)) errors.Add(new FieldError(field, ErrorCodes.StateInvalid));
    }

    private static void ValidateZip(string? zip, List<FieldError> errors)
    {
        const string field = "address.zip";

        if (string.IsNullOrEmpty(zip))
        {
            errors.Add(new FieldError(field, ErrorCodes.FieldRequired));
            return;
        }

        if (!HasZipShape(zip)) errors.Add(new FieldError(field, ErrorCodes.ZipInvalidFormat));
    }

    // ##### or #####-#### with ASCII digits only.
    private static bool HasZipShape(string zip)
    {
        if (zip.Length is not (5 or 10)) return false;

        for (var i = 0; i < zip.Length; i++)
        {
            var c = zip[i];
            if (i == 5 ? c != '-' : c is < '0' or > '9') return false;
        }
        return true;
    }

    // Future is rejected. A date equal to today is accepted. A date before the date of birth is rejected,
    // and equal to the date of birth is accepted (inferred from "before"). Without a date of birth the
    // birth check is skipped, because the date of birth reports its own error.
    private static void ValidateLivingSince(
        DateOnly? livingSince, DateOnly? dateOfBirth, DateOnly today, List<FieldError> errors)
    {
        const string field = "address.livingSince";

        if (livingSince is null)
        {
            errors.Add(new FieldError(field, ErrorCodes.FieldRequired));
            return;
        }

        if (livingSince.Value > today)
        {
            errors.Add(new FieldError(field, ErrorCodes.DateInFuture));
        }
        else if (dateOfBirth is not null && livingSince.Value < dateOfBirth.Value)
        {
            errors.Add(new FieldError(field, ErrorCodes.DateBeforeBirth));
        }
    }
}
