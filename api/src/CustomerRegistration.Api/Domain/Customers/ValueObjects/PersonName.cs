using CustomerRegistration.Api.Domain.Common;
using CustomerRegistration.Api.Domain.Customers;

namespace CustomerRegistration.Api.Domain.Customers.ValueObjects;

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

    public override string ToString() =>
        string.Join(' ', new[] { GivenName, MiddleName, FamilyName, Suffix }.Where(p => p is not null));

    public static DomainResult<PersonName> Create(
        string? givenName, string? middleName, string? familyName, string? suffix)
    {
        var errors = new List<DomainError>();
        ValidatePart("name.givenName", givenName, required: true, PartMaxLength, errors);
        ValidatePart("name.middleName", middleName, required: false, PartMaxLength, errors);
        ValidatePart("name.familyName", familyName, required: true, PartMaxLength, errors);
        ValidatePart("name.suffix", suffix, required: false, SuffixMaxLength, errors);

        return DomainResult<PersonName>.From(errors, () => new PersonName(givenName!, middleName, familyName!, suffix));
    }

    private static void ValidatePart(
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

        if (!HasOnlyAllowedCharacters(value) || !value.Any(char.IsLetter))
        {
            errors.Add(new DomainError(field, CustomerErrorCodes.StringInvalidCharacters));
            return;
        }

        if (value.Length > maxLength)
        {
            errors.Add(new DomainError(field, CustomerErrorCodes.StringTooLong));
        }
    }

    // Unicode letters, space, apostrophe, hyphen, and period. Control characters, digits, and symbols fail.
    private static bool HasOnlyAllowedCharacters(string value) =>
        value.All(c => char.IsLetter(c) || c is ' ' or '\'' or '-' or '.');
}
