using CustomerRegistration.Api.Errors;

namespace CustomerRegistration.Api.Customers.Validation;

/// <summary>
/// Credit inquiry consent rule (R9.1, R9.2, Q16). Consent must be <c>true</c>. Null (missing) and
/// <c>false</c> both give <c>consent.required</c>. The consent text is a placeholder, not legal text.
/// Wrong JSON types (for example the string "true") fail earlier, at deserialization.
/// </summary>
public static class ConsentRules
{
    public const string Field = "creditInquiryConsent";

    public static void Validate(CreateCustomerRequest request, List<FieldError> errors)
    {
        if (request.CreditInquiryConsent is not true)
            errors.Add(new FieldError(Field, ErrorCodes.ConsentRequired));
    }
}
