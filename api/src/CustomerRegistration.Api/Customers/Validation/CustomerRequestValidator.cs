namespace CustomerRegistration.Api.Customers.Validation;

/// <summary>
/// Validates a normalized request and returns every failing field. One section per rules class.
/// All sections always run, so every error is returned together. Error order is stable: sections in
/// the form order (identity, contact, address, housing/employment/income, government ID, consent),
/// and within a section the order of its rules class. Errors never hold submitted values.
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
        ConsentRules.Validate(request, errors);

        return errors;
    }
}
