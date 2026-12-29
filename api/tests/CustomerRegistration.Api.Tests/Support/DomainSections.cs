using CustomerRegistration.Api.Customers;
using CustomerRegistration.Api.Customers.Validation;
using CustomerRegistration.Api.Domain;
using FieldError = CustomerRegistration.Api.Domain.FieldError;

namespace CustomerRegistration.Api.Tests.Support;

/// <summary>
/// Runs the domain value-object factories of one form section on a request, in the same order as
/// <c>Customer.Register</c>, and returns the field errors. Tests use it to check one section at a time.
/// The caller normalizes the request first when it wants production behavior.
/// </summary>
public static class DomainSections
{
    public static List<FieldError> Identity(CreateCustomerRequest request, DateOnly today)
    {
        var d = CustomerRequestValidator.ToDomain(request);
        var errors = new List<FieldError>();
        errors.AddRange(Domain.PersonName.Create(
            d.Name.GivenName, d.Name.MiddleName, d.Name.FamilyName, d.Name.Suffix).Errors);
        errors.AddRange(DateOfBirth.Create(d.DateOfBirth, today).Errors);
        errors.AddRange(Ssn.Create(d.Ssn).Errors);
        return errors;
    }

    public static List<FieldError> Contact(CreateCustomerRequest request)
    {
        var d = CustomerRequestValidator.ToDomain(request);
        var errors = new List<FieldError>();
        errors.AddRange(Email.Create(d.Email).Errors);
        errors.AddRange(PhoneNumber.Create(d.Phone).Errors);
        return errors;
    }

    public static List<FieldError> Address(CreateCustomerRequest request, DateOnly today)
    {
        var d = CustomerRequestValidator.ToDomain(request);
        var a = d.Address;
        return [.. Domain.Address.Create(a.Street, a.Unit, a.City, a.State, a.Zip, a.LivingSince, d.DateOfBirth, today).Errors];
    }

    public static List<FieldError> HousingEmploymentIncome(CreateCustomerRequest request, DateOnly today)
    {
        var d = CustomerRequestValidator.ToDomain(request);
        var errors = new List<FieldError>();
        errors.AddRange(Domain.Housing.Create(d.Housing.Status, d.Housing.MonthlyPayment).Errors);
        errors.AddRange(Domain.Employment.Create(
            d.Employment.Status, d.Employment.EmployerName, d.Employment.JobTitle, d.Employment.StartDate,
            d.DateOfBirth, today).Errors);
        errors.AddRange(Money.CreateGrossAnnualIncome(d.GrossAnnualIncome).Errors);
        return errors;
    }

    public static List<FieldError> GovernmentId(CreateCustomerRequest request, DateOnly today)
    {
        var g = CustomerRequestValidator.ToDomain(request).GovernmentId;
        return [.. Domain.GovernmentId.Create(g.Type, g.Number, g.IssuingAuthority, g.ExpirationDate, today).Errors];
    }
}
