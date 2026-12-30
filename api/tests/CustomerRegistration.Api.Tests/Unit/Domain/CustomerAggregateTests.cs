using CustomerRegistration.Api.Customers;
using CustomerRegistration.Api.Customers.Validation;
using CustomerRegistration.Api.Domain.Common;
using CustomerRegistration.Api.Domain.Customers;
using CustomerRegistration.Api.Domain.Customers.ValueObjects;
using CustomerRegistration.Api.Tests.Support;
using Customer = CustomerRegistration.Api.Domain.Customers.Customer;
using DomainError = CustomerRegistration.Api.Domain.Common.DomainError;

namespace CustomerRegistration.Api.Tests.Unit.DomainModel;

// Aggregate-level tests for task 17.1. Rule cases for each value object live in the *RulesTests files.
public class CustomerAggregateTests
{
    private static readonly DateTime NowUtc = RequestBuilder.ClockT.UtcDateTime;

    private static DomainResult<Customer> Register(CreateCustomerRequest request, string? userAgent = "test-agent") =>
        Customer.Register(
            CustomerRequestValidator.ToDomain(CustomerRequestNormalizer.Normalize(request)),
            RequestBuilder.TodayT, NowUtc, "203.0.113.7", userAgent);

    [Fact]
    public void Valid_data_creates_a_customer_with_one_credit_inquiry_consent()
    {
        var result = Register(RequestBuilder.Valid());

        Assert.True(result.IsSuccess);
        var customer = result.Value;
        Assert.NotEqual(Guid.Empty, customer.Id);
        Assert.Equal(NowUtc, customer.CreatedAtUtc);

        var consent = Assert.Single(customer.ConsentRecords);
        Assert.Equal(customer.Id, consent.CustomerId);
        Assert.Equal("CREDIT_INQUIRY", consent.ConsentType);
        Assert.Equal("consent-v0-placeholder", consent.ConsentVersion);
        Assert.Equal(NowUtc, consent.AcceptedAtUtc);
        Assert.Equal("203.0.113.7", consent.IpAddress);
        Assert.Equal("test-agent", consent.UserAgent);
    }

    [Fact]
    public void Invalid_data_in_several_sections_returns_all_errors_in_section_order()
    {
        var request = RequestBuilder.Valid()
            .WithGivenName(null)
            .WithEmail("not-an-email")
            .WithZip("ZZ")
            .WithGrossAnnualIncome(-1m)
            .WithIdNumber("!")
            .WithConsent(false);

        var result = Register(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            [new DomainError("name.givenName", CustomerErrorCodes.FieldRequired),
             new DomainError("email", CustomerErrorCodes.EmailInvalid),
             new DomainError("address.zip", CustomerErrorCodes.ZipInvalidFormat),
             new DomainError("grossAnnualIncome", CustomerErrorCodes.MoneyOutOfRange),
             new DomainError("governmentId.number", CustomerErrorCodes.IdNumberInvalid),
             new DomainError("creditInquiryConsent", CustomerErrorCodes.ConsentRequired)],
            result.Errors);
    }

    [Fact]
    public void A_failed_registration_has_no_customer()
    {
        var result = Register(RequestBuilder.Valid().WithConsent(null));

        Assert.False(result.IsSuccess);
        Assert.Throws<InvalidOperationException>(() => result.Value);
    }

    [Fact]
    public void Value_object_factories_return_errors_instead_of_invalid_values()
    {
        Assert.False(Ssn.Create("000-00-0000").IsSuccess);
        Assert.False(Email.Create("bad").IsSuccess);
        Assert.False(PhoneNumber.Create("5125550198").IsSuccess);
        Assert.False(DateOfBirth.Create(new DateOnly(2025, 6, 15), RequestBuilder.TodayT).IsSuccess);
        Assert.False(Money.CreateGrossAnnualIncome(1.234m).IsSuccess);
    }

    [Fact]
    public void Sensitive_values_are_not_printed()
    {
        var customer = Register(RequestBuilder.Valid()).Value;

        Assert.DoesNotContain(customer.Ssn.Value, customer.Ssn.ToString());
        Assert.DoesNotContain(customer.GovernmentId.Number, customer.GovernmentId.ToString());
    }

    // The API request enums are mapped to the domain enums by number, so they must stay identical.
    [Fact]
    public void Domain_enums_match_the_request_enums_by_name_and_value()
    {
        AssertSame<CustomerRegistration.Api.Customers.HousingStatus, CustomerRegistration.Api.Domain.Customers.HousingStatus>();
        AssertSame<CustomerRegistration.Api.Customers.EmploymentStatus, CustomerRegistration.Api.Domain.Customers.EmploymentStatus>();
        AssertSame<CustomerRegistration.Api.Customers.GovernmentIdType, CustomerRegistration.Api.Domain.Customers.GovernmentIdType>();
    }

    private static void AssertSame<TRequest, TDomain>()
        where TRequest : struct, Enum
        where TDomain : struct, Enum
    {
        var requestValues = Enum.GetValues<TRequest>().Select(v => (v.ToString(), Convert.ToInt32(v)));
        var domainValues = Enum.GetValues<TDomain>().Select(v => (v.ToString(), Convert.ToInt32(v)));
        Assert.Equal(requestValues, domainValues);
    }
}
