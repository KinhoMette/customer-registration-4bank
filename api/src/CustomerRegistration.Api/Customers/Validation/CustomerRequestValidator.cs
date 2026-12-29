namespace CustomerRegistration.Api.Customers.Validation;

/// <summary>
/// Validates a normalized request and returns every failing field. One section per rules class.
/// "Today" is the UTC date of the injected clock, computed once per call.
/// </summary>
public sealed class CustomerRequestValidator(TimeProvider timeProvider)
{
    public IReadOnlyList<FieldError> Validate(CreateCustomerRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var errors = new List<FieldError>();

        IdentityRules.Validate(request, today, errors);
        ContactRules.Validate(request, errors);
        AddressRules.Validate(request, today, errors);
        HousingEmploymentRules.Validate(request, today, errors);
        GovernmentIdRules.Validate(request, today, errors);

        return errors;
    }
}
