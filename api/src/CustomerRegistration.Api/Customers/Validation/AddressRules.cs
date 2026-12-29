using CustomerRegistration.Api.Errors;

namespace CustomerRegistration.Api.Customers.Validation;

/// <summary>
/// Residential address and start date rules (R5, Q12, Q15, D3, D6). Expects a normalized request
/// (strings trimmed). Null and empty both count as missing for required fields. An empty unit is
/// rejected (D6). Errors never hold the submitted value.
/// </summary>
public static class AddressRules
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

    public static void Validate(CreateCustomerRequest request, DateOnly today, List<FieldError> errors)
    {
        var address = request.Address;

        ValidateText("address.street", address?.Street, required: true, StreetMaxLength, errors);
        ValidateText("address.unit", address?.Unit, required: false, UnitMaxLength, errors);
        ValidateText("address.city", address?.City, required: true, CityMaxLength, errors);
        ValidateState(address?.State, errors);
        ValidateZip(address?.Zip, errors);
        ValidateLivingSince(address?.LivingSince, request.DateOfBirth, today, errors);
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
