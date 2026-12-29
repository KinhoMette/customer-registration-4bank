namespace CustomerRegistration.Api.Domain;

/// <summary>
/// Customer name (R3, Q6, D11). Create expects normalized input: strings trimmed, typographic apostrophe
/// replaced, NFC applied. Null and empty both count as missing for required parts.
/// </summary>
public sealed record PersonName
{
    public const int PartMaxLength = 50;
    public const int SuffixMaxLength = 10;

    private PersonName(string givenName, string? middleName, string familyName, string? suffix)
    {
        GivenName = givenName;
        MiddleName = middleName;
        FamilyName = familyName;
        Suffix = suffix;
    }

    public string GivenName { get; }
    public string? MiddleName { get; }
    public string FamilyName { get; }
    public string? Suffix { get; }

    public static DomainResult<PersonName> Create(
        string? givenName, string? middleName, string? familyName, string? suffix)
    {
        var errors = new List<FieldError>();
        ValidatePart("name.givenName", givenName, required: true, PartMaxLength, errors);
        ValidatePart("name.middleName", middleName, required: false, PartMaxLength, errors);
        ValidatePart("name.familyName", familyName, required: true, PartMaxLength, errors);
        ValidatePart("name.suffix", suffix, required: false, SuffixMaxLength, errors);

        return DomainResult<PersonName>.From(errors, () => new PersonName(givenName!, middleName, familyName!, suffix));
    }

    private static void ValidatePart(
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
}
