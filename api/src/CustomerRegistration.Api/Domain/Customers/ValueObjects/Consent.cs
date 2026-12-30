using CustomerRegistration.Api.Domain.Common;
using CustomerRegistration.Api.Domain.Customers;

namespace CustomerRegistration.Api.Domain.Customers.ValueObjects;

/// <summary>
/// Credit inquiry consent rule (R9.1, R9.2, Q16). Consent must be <c>true</c>. Null (missing) and
/// <c>false</c> both give <c>consent.required</c>. The consent text is a placeholder, not legal text.
/// Wrong JSON types (for example the string "true") fail earlier, at deserialization.
/// </summary>
public sealed record Consent
{
    public const string Field = "creditInquiryConsent";

    private Consent() { }

    public static DomainResult<Consent> Create(bool? consent) =>
        consent is true
            ? DomainResult<Consent>.Success(new Consent())
            : DomainResult<Consent>.Failure([new DomainError(Field, CustomerErrorCodes.ConsentRequired)]);

    public override string ToString() => "Consent(accepted)";
}
