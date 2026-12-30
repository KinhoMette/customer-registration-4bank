namespace CustomerRegistration.Api.Domain.Customers;

/// <summary>Stable validation error codes. They match <c>x-error-codes</c> in docs/api/openapi.yaml. The English messages live in the API layer.</summary>
public static class CustomerErrorCodes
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
}

