using CustomerRegistration.Api.Errors;

namespace CustomerRegistration.Api.Customers.Validation;

/// <summary>
/// Name, date of birth, and SSN rules (R3, Q6 to Q8, D1, D2, D11). Expects a normalized request:
/// strings trimmed, typographic apostrophe replaced, NFC applied. Null and empty both count as missing
/// for required fields.
/// </summary>
public static class IdentityRules
{
    public const int MinAge = 18;
    public const int MaxAge = 120;
    public const int NamePartMaxLength = 50;
    public const int SuffixMaxLength = 10;

    public static void Validate(CreateCustomerRequest request, DateOnly today, List<FieldError> errors)
    {
        var name = request.Name;
        ValidateName("name.givenName", name?.GivenName, required: true, NamePartMaxLength, errors);
        ValidateName("name.middleName", name?.MiddleName, required: false, NamePartMaxLength, errors);
        ValidateName("name.familyName", name?.FamilyName, required: true, NamePartMaxLength, errors);
        ValidateName("name.suffix", name?.Suffix, required: false, SuffixMaxLength, errors);
        ValidateDateOfBirth(request.DateOfBirth, today, errors);
        ValidateSsn(request.Ssn, errors);
    }

    private static void ValidateName(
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

        if (!HasOnlyAllowedCharacters(value) || !value.Any(char.IsLetter))
        {
            errors.Add(new FieldError(field, ErrorCodes.StringInvalidCharacters));
            return;
        }

        if (value.Length > maxLength)
        {
            errors.Add(new FieldError(field, ErrorCodes.StringTooLong));
        }
    }

    // Unicode letters, space, apostrophe, hyphen, and period. Control characters, digits, and symbols fail.
    private static bool HasOnlyAllowedCharacters(string value) =>
        value.All(c => char.IsLetter(c) || c is ' ' or '\'' or '-' or '.');

    private static void ValidateDateOfBirth(DateOnly? dateOfBirth, DateOnly today, List<FieldError> errors)
    {
        const string field = "dateOfBirth";

        if (dateOfBirth is null)
        {
            errors.Add(new FieldError(field, ErrorCodes.FieldRequired));
            return;
        }

        var dob = dateOfBirth.Value;
        if (dob > today)
        {
            errors.Add(new FieldError(field, ErrorCodes.DateInFuture));
            return;
        }

        var age = AgeInWholeYears(dob, today);
        if (age < MinAge) errors.Add(new FieldError(field, ErrorCodes.DobTooYoung));
        else if (age > MaxAge) errors.Add(new FieldError(field, ErrorCodes.DobTooOld));
    }

    /// <summary>
    /// Whole years on <paramref name="today"/>. A 02/29 birthday falls on 02/28 in non-leap years
    /// (DateOnly.AddYears behavior, D1). Callers pass a date on or after <paramref name="dateOfBirth"/>.
    /// </summary>
    public static int AgeInWholeYears(DateOnly dateOfBirth, DateOnly today)
    {
        var age = today.Year - dateOfBirth.Year;
        if (dateOfBirth.AddYears(age) > today) age--;
        return age;
    }

    private static void ValidateSsn(string? ssn, List<FieldError> errors)
    {
        const string field = "ssn";

        if (string.IsNullOrEmpty(ssn))
        {
            errors.Add(new FieldError(field, ErrorCodes.FieldRequired));
            return;
        }

        if (!HasSsnShape(ssn))
        {
            errors.Add(new FieldError(field, ErrorCodes.SsnInvalidFormat));
            return;
        }

        var areaIsInvalid = ssn.StartsWith("000", StringComparison.Ordinal)
            || ssn.StartsWith("666", StringComparison.Ordinal);
        var groupIsInvalid = ssn.AsSpan(4, 2) is "00";
        var serialIsInvalid = ssn.AsSpan(7, 4) is "0000";
        if (areaIsInvalid || groupIsInvalid || serialIsInvalid)
        {
            errors.Add(new FieldError(field, ErrorCodes.SsnInvalidNumber));
        }
    }

    // Exactly ###-##-#### with ASCII digits only. No trailing characters of any kind.
    private static bool HasSsnShape(string ssn)
    {
        if (ssn.Length != 11) return false;
        for (var i = 0; i < ssn.Length; i++)
        {
            var c = ssn[i];
            var isHyphenPosition = i is 3 or 6;
            if (isHyphenPosition ? c != '-' : c is < '0' or > '9') return false;
        }
        return true;
    }
}
