using CustomerRegistration.Api.Customers;
using CustomerRegistration.Api.Customers.Validation;
using CustomerRegistration.Api.Domain.Common;
using CustomerRegistration.Api.Domain.Customers;
using CustomerRegistration.Api.Domain.Customers.ValueObjects;
using DomainError = CustomerRegistration.Api.Domain.Common.DomainError;

namespace CustomerRegistration.Api.Tests.Support;

/// <summary>
/// Runs the domain value-object factories of one form section on a request, in the same order as
/// <c>Customer.Register</c>, and returns the field errors. Tests use it to check one section at a time.
/// The caller normalizes the request first when it wants production behavior.
/// </summary>
public static class DomainSections
{
    public static List<DomainError> Identity(CreateCustomerRequest request, DateOnly today)
    {
        var d = CustomerRequestValidator.ToDomain(request);
        var errors = new List<DomainError>();
        errors.AddRange(CustomerRegistration.Api.Domain.Customers.ValueObjects.PersonName.Create(
            d.Name.GivenName, d.Name.MiddleName, d.Name.FamilyName, d.Name.Suffix).Errors);
        errors.AddRange(DateOfBirth.Create(d.DateOfBirth, today).Errors);
        errors.AddRange(Ssn.Create(d.Ssn).Errors);
        return errors;
    }

    public static List<DomainError> Contact(CreateCustomerRequest request)
    {
        var d = CustomerRequestValidator.ToDomain(request);
        var errors = new List<DomainError>();
        errors.AddRange(Email.Create(d.Email).Errors);
        errors.AddRange(PhoneNumber.Create(d.Phone).Errors);
        return errors;
    }

    public static List<DomainError> Address(CreateCustomerRequest request, DateOnly today)
    {
        var d = CustomerRequestValidator.ToDomain(request);
        var a = d.Address;
        return [.. CustomerRegistration.Api.Domain.Customers.ValueObjects.Address.Create(a.Street, a.Unit, a.City, a.State, a.Zip, a.LivingSince, d.DateOfBirth, today).Errors];
    }

    public static List<DomainError> HousingEmploymentIncome(CreateCustomerRequest request, DateOnly today)
    {
        var d = CustomerRequestValidator.ToDomain(request);
        var errors = new List<DomainError>();
        errors.AddRange(CustomerRegistration.Api.Domain.Customers.ValueObjects.Housing.Create(d.Housing.Status, d.Housing.MonthlyPayment).Errors);
        errors.AddRange(CustomerRegistration.Api.Domain.Customers.ValueObjects.Employment.Create(
            d.Employment.Status, d.Employment.EmployerName, d.Employment.JobTitle, d.Employment.StartDate,
            d.DateOfBirth, today).Errors);
        errors.AddRange(Money.CreateGrossAnnualIncome(d.GrossAnnualIncome).Errors);
        return errors;
    }

    public static List<DomainError> GovernmentId(CreateCustomerRequest request, DateOnly today)
    {
        var g = CustomerRequestValidator.ToDomain(request).GovernmentId;
        return [.. CustomerRegistration.Api.Domain.Customers.ValueObjects.GovernmentId.Create(g.Type, g.Number, g.IssuingAuthority, g.ExpirationDate, today).Errors];
    }
}
