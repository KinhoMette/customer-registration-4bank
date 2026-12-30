using CustomerRegistration.Api.Domain.Common;
using CustomerRegistration.Api.Domain.Customers;
using CustomerRegistration.Api.Domain.Customers.ValueObjects;

namespace CustomerRegistration.Api.Application;

public sealed record GovernmentIdView(GovernmentIdType Type, string IssuingAuthority, DateOnly ExpirationDate);

/// <summary>
/// Masked read model returned by the use cases. It has the last 4 digits of the SSN only. It has no full SSN,
/// ID number, consent record, hash, or ciphertext.
/// </summary>
public sealed record CustomerView(
    Guid Id,
    DateTime CreatedAtUtc,
    NameData Name,
    DateOnly DateOfBirth,
    string SsnLast4,
    string Email,
    string Phone,
    AddressData Address,
    HousingData Housing,
    EmploymentData Employment,
    decimal GrossAnnualIncome,
    GovernmentIdView GovernmentId)
{
    public static CustomerView From(Customer customer)
    {
        ArgumentNullException.ThrowIfNull(customer);
        return new CustomerView(
            customer.Id,
            customer.CreatedAtUtc,
            new NameData(
                customer.Name.GivenName, customer.Name.MiddleName, customer.Name.FamilyName, customer.Name.Suffix),
            customer.DateOfBirth.Value,
            customer.Ssn.Last4,
            customer.Email.Value,
            customer.Phone.Value,
            new AddressData(
                customer.Address.Street, customer.Address.Unit, customer.Address.City, customer.Address.State,
                customer.Address.Zip, customer.Address.LivingSince),
            new HousingData(customer.Housing.Status, customer.Housing.MonthlyPayment?.Amount),
            new EmploymentData(
                customer.Employment.Status, customer.Employment.EmployerName, customer.Employment.JobTitle,
                customer.Employment.StartDate),
            customer.GrossAnnualIncome.Amount,
            new GovernmentIdView(
                customer.GovernmentId.Type, customer.GovernmentId.IssuingAuthority,
                customer.GovernmentId.ExpirationDate));
    }
}
