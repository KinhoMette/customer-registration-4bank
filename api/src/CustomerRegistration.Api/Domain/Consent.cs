namespace CustomerRegistration.Api.Domain;

/// <summary>
/// Credit inquiry consent rule (R9.1, R9.2, Q16). Consent must be <c>true</c>. Null (missing) and
/// <c>false</c> both give <c>consent.required</c>. The consent text is a placeholder, not legal text.
/// Wrong JSON types (for example the string "true") fail earlier, at deserialization.
/// </summary>
public static class Consent
{
    public const string Field = "creditInquiryConsent";

    public static DomainResult<bool> Accept(bool? consent) =>
        consent is true
            ? DomainResult<bool>.Success(true)
            : DomainResult<bool>.Failure([new FieldError(Field, ErrorCodes.ConsentRequired)]);
}
