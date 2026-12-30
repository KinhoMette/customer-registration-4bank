using CustomerRegistration.Api.Domain.Common;
using CustomerRegistration.Api.Domain.Customers;
using CustomerRegistration.Api.Domain.Customers.ValueObjects;

namespace CustomerRegistration.Api.Customers.Validation;

/// <summary>
/// Thin adapter between the request model and the domain. It maps a normalized request to domain input,
/// runs <see cref="Domain.Customers.Customer.Register"/>, and returns every failing field. All sections always run,
/// so every error is returned together. Error order is stable: identity, contact, address,
/// housing/employment/income, government ID, consent. Errors never hold submitted values.
/// "Today" is the UTC date of the injected clock, computed once per call.
/// The rules live in the Domain value objects. This class goes away when the Application layer takes over (17.3).
/// </summary>
public sealed class CustomerRequestValidator(TimeProvider timeProvider)
{
    // The validator never stores the customer, so the consent values here are placeholders.
    private const string PlaceholderIp = "0.0.0.0";

    public IReadOnlyList<DomainError> Validate(CreateCustomerRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var today = DateOnly.FromDateTime(now);

        var result = Domain.Customers.Customer.Register(ToDomain(request), today, now, PlaceholderIp, userAgent: null);
        return result.Errors;
    }

    /// <summary>Maps a request to domain input. Missing sections become sections with null values.</summary>
    public static CustomerRegistrationData ToDomain(CreateCustomerRequest request)
    {
        var name = request.Name;
        var address = request.Address;
        var housing = request.Housing;
        var employment = request.Employment;
        var id = request.GovernmentId;

        // The enums have the same members in the same order, so an undefined number stays undefined
        // and the domain reports enum.invalid for it.
        return new CustomerRegistrationData(
            new NameData(name?.GivenName, name?.MiddleName, name?.FamilyName, name?.Suffix),
            request.DateOfBirth,
            request.Ssn,
            request.Email,
            request.Phone,
            new AddressData(address?.Street, address?.Unit, address?.City, address?.State, address?.Zip, address?.LivingSince),
            new HousingData((Domain.Customers.HousingStatus?)(int?)housing?.Status, housing?.MonthlyPayment),
            new EmploymentData(
                (Domain.Customers.EmploymentStatus?)(int?)employment?.Status,
                employment?.EmployerName, employment?.JobTitle, employment?.StartDate),
            request.GrossAnnualIncome,
            new GovernmentIdData(
                (Domain.Customers.GovernmentIdType?)(int?)id?.Type, id?.Number, id?.IssuingAuthority, id?.ExpirationDate),
            request.CreditInquiryConsent);
    }
}
