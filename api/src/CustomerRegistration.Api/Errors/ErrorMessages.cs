using CustomerRegistration.Api.Domain.Customers;

namespace CustomerRegistration.Api.Errors;

/// <summary>
/// Fixed English message for every validation error code. The codes live in the domain
/// (<see cref="CustomerErrorCodes"/>) and match <c>x-error-codes</c> in docs/api/openapi.yaml. Messages never
/// contain the submitted value and have no placeholders. The domain holds no UI text.
/// </summary>
public static class ErrorMessages
{
    /// <summary>Code to fixed message.</summary>
    public static readonly IReadOnlyDictionary<string, string> Messages = new Dictionary<string, string>
    {
        [CustomerErrorCodes.FieldRequired] = "This field is required.",
        [CustomerErrorCodes.FieldNotAllowed] = "This field is not allowed for the selected options.",
        [CustomerErrorCodes.StringEmpty] = "This field must not be empty.",
        [CustomerErrorCodes.StringTooLong] = "This value is too long.",
        [CustomerErrorCodes.StringInvalidCharacters] = "This value contains characters that are not allowed.",
        [CustomerErrorCodes.DateInvalid] = "Enter a valid date in MM/DD/YYYY format.",
        [CustomerErrorCodes.DateInFuture] = "This date must not be in the future.",
        [CustomerErrorCodes.DateBeforeBirth] = "This date must not be before the date of birth.",
        [CustomerErrorCodes.DobTooYoung] = "The customer must be at least 18 years old.",
        [CustomerErrorCodes.DobTooOld] = "The date of birth is out of the accepted range.",
        [CustomerErrorCodes.SsnInvalidFormat] = "SSN must be in the format 123-45-6789.",
        [CustomerErrorCodes.SsnInvalidNumber] = "This SSN is not a valid number.",
        [CustomerErrorCodes.EmailInvalid] = "Enter a valid email address.",
        [CustomerErrorCodes.PhoneInvalid] = "Enter a valid US phone number.",
        [CustomerErrorCodes.StateInvalid] = "Select a valid US state.",
        [CustomerErrorCodes.ZipInvalidFormat] = "ZIP code must be 5 digits or ZIP+4.",
        [CustomerErrorCodes.EnumInvalid] = "Select one of the allowed options.",
        [CustomerErrorCodes.MoneyInvalid] = "Enter a valid amount in USD.",
        [CustomerErrorCodes.MoneyOutOfRange] = "This amount is outside the accepted range.",
        [CustomerErrorCodes.IdNumberInvalid] = "The ID number format is not valid.",
        [CustomerErrorCodes.IdIssuingAuthorityInvalid] = "The issuing authority is not valid for this ID type.",
        [CustomerErrorCodes.IdExpired] = "The ID has expired.",
        [CustomerErrorCodes.IdExpirationTooFar] = "The ID expiration date is too far in the future.",
        [CustomerErrorCodes.ConsentRequired] = "Consent to the credit inquiry is required.",
    };

    /// <summary>All codes in catalog order.</summary>
    public static IReadOnlyCollection<string> All => Messages.Keys.ToArray();

    /// <summary>Returns the fixed message for a code. Throws for an unknown code.</summary>
    public static string MessageFor(string code) =>
        Messages.TryGetValue(code, out var message)
            ? message
            : throw new ArgumentOutOfRangeException(nameof(code), "Unknown error code.");
}

