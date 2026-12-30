using CustomerRegistration.Api.Customers;
using CustomerRegistration.Api.Customers.Validation;
using CustomerErrorCodes = CustomerRegistration.Api.Domain.Customers.CustomerErrorCodes;
using DomainError = CustomerRegistration.Api.Domain.Common.DomainError;
using CustomerRegistration.Api.Tests.Support;

namespace CustomerRegistration.Api.Tests.Unit.Validation;

// Covers consent (docs/qa/test-plan.md TC-R9-004, 006) and the combined validator (all sections,
// all errors together, stable order, no submitted values in errors).
public class CustomerRequestValidatorTests
{
    private static readonly CustomerRequestValidator Validator = new(new FixedTimeProvider(RequestBuilder.ClockT));

    private static IReadOnlyList<DomainError> Run(CreateCustomerRequest request) =>
        Validator.Validate(CustomerRequestNormalizer.Normalize(request));

    // Section order documented on CustomerRequestValidator.
    private static readonly string[] SectionOrder =
        ["name|dateOfBirth|ssn", "email|phone", "address", "housing|employment|grossAnnualIncome",
         "governmentId", "creditInquiryConsent"];

    private static int SectionOf(string field)
    {
        var root = field.Split('.')[0];
        return Array.FindIndex(SectionOrder, s => s.Split('|').Contains(root));
    }

    // Distinctive submitted values that must never appear in an error.
    private const string BadEmail = "leak-probe-email";
    private const string BadZip = "ZZ-LEAK-ZIP";
    private const string BadIdNumber = "LEAK!ID#PROBE";

    private static CreateCustomerRequest InvalidInEverySection() =>
        RequestBuilder.Valid()
            .WithGivenName(null)                                 // identity
            .WithEmail(BadEmail)                                 // contact
            .WithZip(BadZip)                                     // address
            .WithGrossAnnualIncome(-1m)                          // housing, employment, income
            .WithIdNumber(BadIdNumber)                           // government ID
            .WithConsent(false);                                 // consent

    [Fact]
    public void Fully_valid_request_has_no_errors() =>
        Assert.Empty(Run(RequestBuilder.Valid()));

    [Theory]
    [InlineData(null)]
    [InlineData(false)]
    public void Missing_or_false_consent_is_the_only_error(bool? consent)
    {
        var errors = Run(RequestBuilder.Valid().WithConsent(consent));

        Assert.Equal([new DomainError("creditInquiryConsent", CustomerErrorCodes.ConsentRequired)], errors);
    }

    [Fact]
    public void Consent_true_is_accepted() =>
        Assert.Empty(Run(RequestBuilder.Valid().WithConsent(true)));

    [Fact]
    public void Request_invalid_in_every_section_returns_errors_from_each_section()
    {
        var errors = Run(InvalidInEverySection());

        var sections = errors.Select(e => SectionOf(e.Field)).Distinct().Order().ToArray();
        Assert.Equal(Enumerable.Range(0, SectionOrder.Length), sections);
    }

    [Fact]
    public void Errors_follow_the_documented_section_order()
    {
        var errors = Run(InvalidInEverySection());

        Assert.All(errors, e => Assert.True(SectionOf(e.Field) >= 0, $"Unknown section for {e.Field}"));
        var indexes = errors.Select(e => SectionOf(e.Field)).ToArray();
        Assert.Equal(indexes.Order(), indexes);
    }

    [Fact]
    public void Error_list_is_identical_across_runs()
    {
        var first = Run(InvalidInEverySection());
        var second = Run(InvalidInEverySection());

        Assert.Equal(first, second);
    }

    [Fact]
    public void Errors_never_hold_submitted_values()
    {
        var errors = Run(InvalidInEverySection());

        foreach (var error in errors)
        {
            foreach (var probe in new[] { BadEmail, BadZip, BadIdNumber })
            {
                Assert.DoesNotContain(probe, error.Field, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain(probe, error.Code, StringComparison.OrdinalIgnoreCase);
            }
        }
    }

    [Fact]
    public void Empty_request_reports_every_required_field_without_throwing()
    {
        var empty = new CreateCustomerRequest(null, null, null, null, null, null, null, null, null, null, null);

        var errors = Run(empty);

        Assert.Contains(errors, e => e.Field == "creditInquiryConsent" && e.Code == CustomerErrorCodes.ConsentRequired);
        Assert.Equal(SectionOrder.Length, errors.Select(e => SectionOf(e.Field)).Distinct().Count());
    }
}
