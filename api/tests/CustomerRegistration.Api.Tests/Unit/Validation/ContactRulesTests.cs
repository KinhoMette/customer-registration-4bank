using CustomerRegistration.Api.Customers;
using CustomerRegistration.Api.Customers.Validation;
using CustomerErrorCodes = CustomerRegistration.Api.Domain.Customers.CustomerErrorCodes;
using DomainError = CustomerRegistration.Api.Domain.Common.DomainError;
using CustomerRegistration.Api.Tests.Support;

namespace CustomerRegistration.Api.Tests.Unit.Validation;

// Covers docs/qa/test-plan.md R4 (TC-R4-001 to TC-R4-029) at unit level. The request goes through the
// normalizer first, as in production.
public class ContactRulesTests
{
    private static List<DomainError> Run(CreateCustomerRequest request)
    {
        var errors = new List<DomainError>();
        errors.AddRange(DomainSections.Contact(CustomerRequestNormalizer.Normalize(request)));
        return errors;
    }

    private static void AssertOnly(List<DomainError> errors, string field, string code) =>
        Assert.Equal([new DomainError(field, code)], errors);

    private static string EmailOfLength(int total)
    {
        // local (64) + "@" + labels of at most 63 characters ending in ".com"
        var local = new string('a', 64);
        var domainLength = total - local.Length - 1;
        var labels = new List<string>();
        var remaining = domainLength - ".com".Length;
        while (remaining > 0)
        {
            var take = Math.Min(remaining - (remaining > 63 ? 1 : 0), 63);
            labels.Add(new string('b', take));
            remaining -= take + 1;
        }
        return local + "@" + string.Join('.', labels) + ".com";
    }

    [Fact]
    public void Valid_request_has_no_contact_errors() =>
        Assert.Empty(Run(RequestBuilder.Valid()));

    // TC-R4-001, 007
    [Theory]
    [InlineData("michael.davis@example.com")]
    [InlineData("a+b@example.com")]
    [InlineData("a.b@example.com")]
    [InlineData("a@sub.example.co")]
    [InlineData("a@my-host.example.com")]
    public void Valid_emails_are_accepted(string email) =>
        Assert.Empty(Run(RequestBuilder.Valid().WithEmail(email)));

    // TC-R4-002
    [Fact]
    public void Mixed_case_email_is_accepted_after_normalization() =>
        Assert.Empty(Run(RequestBuilder.Valid().WithEmail("Michael.Davis@Example.COM")));

    // TC-R4-008 (G8): the normalizer trims, so surrounding spaces are accepted.
    [Fact]
    public void Surrounding_spaces_on_email_and_phone_are_trimmed_by_the_normalizer() =>
        Assert.Empty(Run(RequestBuilder.Valid().WithEmail("  a@example.com ").WithPhone("  512-555-0198 ")));

    // TC-R4-003, 004
    [Fact]
    public void Email_length_boundary_is_254()
    {
        var at254 = EmailOfLength(254);
        var at255 = EmailOfLength(255);
        Assert.Equal(254, at254.Length);
        Assert.Equal(255, at255.Length);
        Assert.Empty(Run(RequestBuilder.Valid().WithEmail(at254)));
        AssertOnly(Run(RequestBuilder.Valid().WithEmail(at255)), "email", CustomerErrorCodes.EmailInvalid);
    }

    // D10: local part 1 to 64 characters.
    [Fact]
    public void Email_local_part_boundary_is_64()
    {
        Assert.Empty(Run(RequestBuilder.Valid().WithEmail(new string('a', 64) + "@example.com")));
        AssertOnly(
            Run(RequestBuilder.Valid().WithEmail(new string('a', 65) + "@example.com")),
            "email", CustomerErrorCodes.EmailInvalid);
    }

    // TC-R4-005
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Missing_email_is_required(string? value) =>
        AssertOnly(Run(RequestBuilder.Valid().WithEmail(value)), "email", CustomerErrorCodes.FieldRequired);

    // TC-R4-006, 009, 010 (ASCII-only decision is pending with the owner)
    [Theory]
    [InlineData("plainaddress")]
    [InlineData("@example.com")]
    [InlineData("a@")]
    [InlineData("a@@example.com")]
    [InlineData("a b@example.com")]
    [InlineData("a@example")]
    [InlineData("a@.com")]
    [InlineData("a@example..com")]
    [InlineData("a@example.com.")]
    [InlineData("a@-example.com")]
    [InlineData("a@example-.com")]
    [InlineData("a@exa_mple.com")]
    [InlineData(".a@example.com")]
    [InlineData("a.@example.com")]
    [InlineData("a..b@example.com")]
    [InlineData("a@example.com,b@example.com")]
    [InlineData("a@example.com b@example.com")]
    [InlineData("\"a b\"@example.com")]
    [InlineData("jos\u00e9@example.com")]
    [InlineData("a@exa\u00e9mple.com")]
    public void Invalid_email_syntax_is_rejected(string email) =>
        AssertOnly(Run(RequestBuilder.Valid().WithEmail(email)), "email", CustomerErrorCodes.EmailInvalid);

    [Fact]
    public void Email_domain_label_boundary_is_63()
    {
        Assert.Empty(Run(RequestBuilder.Valid().WithEmail("a@" + new string('b', 63) + ".com")));
        AssertOnly(
            Run(RequestBuilder.Valid().WithEmail("a@" + new string('b', 64) + ".com")),
            "email", CustomerErrorCodes.EmailInvalid);
    }

    // TC-R4-013, 017, 018
    [Theory]
    [InlineData("+1 (512) 555-0198")]
    [InlineData("512-555-0198")]
    [InlineData("(512) 555-0198")]
    [InlineData("512.555.0198")]
    [InlineData("5125550198")]
    [InlineData("+15125550198")]
    [InlineData("+1 512 555 0198")]
    [InlineData("1-512-555-0198")]
    public void Common_phone_shapes_are_accepted(string phone) =>
        Assert.Empty(Run(RequestBuilder.Valid().WithPhone(phone)));

    // TC-R4-015, 016
    [Theory]
    [InlineData("+1 (212) 555-0198")]
    [InlineData("+1 (912) 555-0198")]
    [InlineData("+1 (512) 255-0198")]
    [InlineData("+1 (512) 955-0198")]
    public void Area_code_and_exchange_starting_with_2_or_9_are_accepted(string phone) =>
        Assert.Empty(Run(RequestBuilder.Valid().WithPhone(phone)));

    // TC-R4-014
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Missing_phone_is_required(string? value) =>
        AssertOnly(Run(RequestBuilder.Valid().WithPhone(value)), "phone", CustomerErrorCodes.FieldRequired);

    // TC-R4-021 to 024
    [Theory]
    [InlineData("+1 (012) 555-0198")]
    [InlineData("+1 (112) 555-0198")]
    [InlineData("+1 (512) 055-0198")]
    [InlineData("+1 (512) 155-0198")]
    public void Area_code_or_exchange_starting_with_0_or_1_is_rejected(string phone) =>
        AssertOnly(Run(RequestBuilder.Valid().WithPhone(phone)), "phone", CustomerErrorCodes.PhoneInvalid);

    // TC-R4-025, 026, 027, 028
    [Theory]
    [InlineData("+44 20 7946 0958")]
    [InlineData("+52 55 5550 0198")]
    [InlineData("512-555-019")]
    [InlineData("+1 512 555 01980")]
    [InlineData("555-0198")]
    [InlineData("512-555-CALL")]
    [InlineData("512-555-0198 x12")]
    [InlineData("512-555-0198;ext=1")]
    [InlineData("512-555-0198, 512-555-0199")]
    [InlineData("not a phone")]
    public void Other_country_wrong_digit_count_letters_and_lists_are_rejected(string phone) =>
        AssertOnly(Run(RequestBuilder.Valid().WithPhone(phone)), "phone", CustomerErrorCodes.PhoneInvalid);

    // An un-normalized value must never pass: the validator accepts only +1 and 10 ASCII digits.
    [Theory]
    [InlineData("5125550198")]
    [InlineData("+1 (512) 555-0198")]
    [InlineData("+15125550198 ")]
    [InlineData("+1512555019\u0668")]
    public void Phone_that_skipped_normalization_is_rejected(string phone)
    {
        var errors = new List<DomainError>();
        errors.AddRange(DomainSections.Contact(RequestBuilder.Valid().WithPhone(phone)));
        AssertOnly(errors, "phone", CustomerErrorCodes.PhoneInvalid);
    }

    [Fact]
    public void Email_and_phone_errors_are_reported_together_without_submitted_values()
    {
        var errors = Run(RequestBuilder.Valid().WithEmail("secret-value").WithPhone("secret-phone"));
        Assert.Equal(
            [new DomainError("email", CustomerErrorCodes.EmailInvalid), new DomainError("phone", CustomerErrorCodes.PhoneInvalid)],
            errors);
        Assert.DoesNotContain(errors, e => e.Field.Contains("secret") || e.Code.Contains("secret"));
    }

    [Fact]
    public void Validator_runs_contact_rules()
    {
        var validator = new CustomerRequestValidator(new FixedTimeProvider(RequestBuilder.ClockT));
        var errors = validator.Validate(RequestBuilder.Valid().WithEmail("bad").WithPhone(null));
        Assert.Equal(
            [new DomainError("email", CustomerErrorCodes.EmailInvalid), new DomainError("phone", CustomerErrorCodes.FieldRequired)],
            errors);
    }
}
