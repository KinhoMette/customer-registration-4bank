namespace CustomerRegistration.Api.Errors;

/// <summary>
/// Every validation error code with its fixed English message. The codes match
/// <c>x-error-codes</c> in docs/api/openapi.yaml. Messages never contain the submitted value
/// and have no placeholders.
/// </summary>
public static class ErrorCodes
{
    public const string FieldRequired = "field.required";
    public const string FieldNotAllowed = "field.not_allowed";
    public const string StringEmpty = "string.empty";
    public const string StringTooLong = "string.too_long";
    public const string StringInvalidCharacters = "string.invalid_characters";
    public const string DateInvalid = "date.invalid";
    public const string DateInFuture = "date.in_future";
    public const string DateBeforeBirth = "date.before_birth";
    public const string DobTooYoung = "dob.too_young";
    public const string DobTooOld = "dob.too_old";
    public const string SsnInvalidFormat = "ssn.invalid_format";
    public const string SsnInvalidNumber = "ssn.invalid_number";
    public const string EmailInvalid = "email.invalid";
    public const string PhoneInvalid = "phone.invalid";
    public const string StateInvalid = "state.invalid";
    public const string ZipInvalidFormat = "zip.invalid_format";
    public const string EnumInvalid = "enum.invalid";
    public const string MoneyInvalid = "money.invalid";
    public const string MoneyOutOfRange = "money.out_of_range";
    public const string IdNumberInvalid = "id.number_invalid";
    public const string IdIssuingAuthorityInvalid = "id.issuing_authority_invalid";
    public const string IdExpired = "id.expired";
    public const string IdExpirationTooFar = "id.expiration_too_far";
    public const string ConsentRequired = "consent.required";

    /// <summary>Code to fixed message.</summary>
    public static readonly IReadOnlyDictionary<string, string> Messages = new Dictionary<string, string>
    {
        [FieldRequired] = "This field is required.",
        [FieldNotAllowed] = "This field is not allowed for the selected options.",
        [StringEmpty] = "This field must not be empty.",
        [StringTooLong] = "This value is too long.",
        [StringInvalidCharacters] = "This value contains characters that are not allowed.",
        [DateInvalid] = "Enter a valid date in MM/DD/YYYY format.",
        [DateInFuture] = "This date must not be in the future.",
        [DateBeforeBirth] = "This date must not be before the date of birth.",
        [DobTooYoung] = "The customer must be at least 18 years old.",
        [DobTooOld] = "The date of birth is out of the accepted range.",
        [SsnInvalidFormat] = "SSN must be 9 digits, with or without dashes.",
        [SsnInvalidNumber] = "This SSN is not a valid number.",
        [EmailInvalid] = "Enter a valid email address.",
        [PhoneInvalid] = "Enter a valid US phone number.",
        [StateInvalid] = "Select a valid US state.",
        [ZipInvalidFormat] = "ZIP code must be 5 digits or ZIP+4.",
        [EnumInvalid] = "Select one of the allowed options.",
        [MoneyInvalid] = "Enter a valid amount in USD.",
        [MoneyOutOfRange] = "This amount is outside the accepted range.",
        [IdNumberInvalid] = "The ID number format is not valid.",
        [IdIssuingAuthorityInvalid] = "The issuing authority is not valid for this ID type.",
        [IdExpired] = "The ID has expired.",
        [IdExpirationTooFar] = "The ID expiration date is too far in the future.",
        [ConsentRequired] = "Consent to the credit inquiry is required.",
    };

    /// <summary>All codes in catalog order.</summary>
    public static IReadOnlyCollection<string> All => Messages.Keys.ToArray();

    /// <summary>Returns the fixed message for a code. Throws for an unknown code.</summary>
    public static string MessageFor(string code) =>
        Messages.TryGetValue(code, out var message)
            ? message
            : throw new ArgumentOutOfRangeException(nameof(code), "Unknown error code.");
}
