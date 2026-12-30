using CustomerRegistration.Api.Errors;
using CustomerRegistration.Api.Customers;
using CustomerRegistration.Api.Customers.Validation;
using CustomerErrorCodes = CustomerRegistration.Api.Domain.Customers.CustomerErrorCodes;
using DomainError = CustomerRegistration.Api.Domain.Common.DomainError;
using CustomerRegistration.Api.Tests.Support;

namespace CustomerRegistration.Api.Tests.Unit.Validation;

// Covers docs/qa/test-plan.md R5 (TC-R5-001 to TC-R5-031) at unit level. The request goes through the
// normalizer first, as in production.
public class AddressRulesTests
{
    private static List<DomainError> Run(CreateCustomerRequest request, DateOnly? today = null)
    {
        var errors = new List<DomainError>();
        errors.AddRange(DomainSections.Address(CustomerRequestNormalizer.Normalize(request), today ?? RequestBuilder.TodayT));
        return errors;
    }

    private static void AssertOnly(List<DomainError> errors, string field, string code) =>
        Assert.Equal([new DomainError(field, code)], errors);

    [Fact]
    public void Valid_request_has_no_address_errors() =>
        Assert.Empty(Run(RequestBuilder.Valid()));

    // TC-R5-001, 003, 006
    [Theory]
    [InlineData("street", 1, 100)]
    [InlineData("city", 1, 60)]
    [InlineData("unit", 1, 30)]
    public void Text_length_boundaries_are_accepted(string which, int min, int max)
    {
        foreach (var length in new[] { min, max })
            Assert.Empty(Run(WithText(RequestBuilder.Valid(), which, new string('a', length))));
    }

    [Theory]
    [InlineData("street", 101)]
    [InlineData("city", 61)]
    [InlineData("unit", 31)]
    public void Text_over_the_maximum_is_too_long(string which, int length) =>
        AssertOnly(
            Run(WithText(RequestBuilder.Valid(), which, new string('a', length))),
            $"address.{which}", CustomerErrorCodes.StringTooLong);

    // TC-R5-002, 004: null, empty, and whitespace-only (trimmed to empty) mean missing.
    [Theory]
    [InlineData("street", null)]
    [InlineData("street", "")]
    [InlineData("street", "   ")]
    [InlineData("city", null)]
    [InlineData("city", "")]
    [InlineData("city", "  ")]
    public void Missing_street_or_city_is_required(string which, string? value) =>
        AssertOnly(Run(WithText(RequestBuilder.Valid(), which, value)), $"address.{which}", CustomerErrorCodes.FieldRequired);

    // TC-R5-005
    [Fact]
    public void Omitted_unit_is_accepted() =>
        Assert.Empty(Run(RequestBuilder.Valid().WithUnit(null)));

    // TC-R5-007 (D6): empty or whitespace unit is rejected.
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Empty_unit_is_rejected(string value) =>
        AssertOnly(Run(RequestBuilder.Valid().WithUnit(value)), "address.unit", CustomerErrorCodes.StringEmpty);

    // TC-R5-008, 009, 026
    [Theory]
    [InlineData("412 W 4th St")]
    [InlineData("Cañon St")]
    [InlineData("PO Box 123")]
    public void Ordinary_street_values_are_accepted(string street) =>
        Assert.Empty(Run(RequestBuilder.Valid().WithStreet(street)));

    [Fact]
    public void City_with_punctuation_is_accepted() =>
        Assert.Empty(Run(RequestBuilder.Valid().WithCity("St. Paul")));

    // TC-R5-010
    [Theory]
    [InlineData("street")]
    [InlineData("city")]
    [InlineData("unit")]
    public void Control_characters_are_rejected(string which) =>
        AssertOnly(
            Run(WithText(RequestBuilder.Valid(), which, "ab\u0007cd")),
            $"address.{which}", CustomerErrorCodes.StringInvalidCharacters);

    // TC-R5-011: the normalizer trims.
    [Fact]
    public void Surrounding_spaces_are_trimmed_by_the_normalizer() =>
        Assert.Empty(Run(RequestBuilder.Valid().WithStreet("  412 W 4th St ").WithCity(" Austin ").WithUnit(" Apt 12 ")));

    // TC-R5-012, 013, 014
    [Fact]
    public void All_fifty_states_and_dc_are_accepted()
    {
        Assert.Equal(51, CustomerRegistration.Api.Domain.Customers.ValueObjects.UsState.Codes.Count);
        foreach (var state in CustomerRegistration.Api.Domain.Customers.ValueObjects.UsState.Codes)
            Assert.Empty(Run(RequestBuilder.Valid().WithState(state)));
    }

    // TC-R5-015 to 017
    [Theory]
    [InlineData("PR")]
    [InlineData("GU")]
    [InlineData("VI")]
    [InlineData("AS")]
    [InlineData("MP")]
    [InlineData("AA")]
    [InlineData("AE")]
    [InlineData("AP")]
    [InlineData("tx")]
    [InlineData("Tx")]
    [InlineData("XX")]
    [InlineData("Texas")]
    [InlineData("T")]
    [InlineData("TXX")]
    [InlineData("T1")]
    [InlineData("12")]
    public void Invalid_state_is_rejected(string state) =>
        AssertOnly(Run(RequestBuilder.Valid().WithState(state)), "address.state", CustomerErrorCodes.StateInvalid);

    // TC-R5-018
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Missing_state_is_required(string? state) =>
        AssertOnly(Run(RequestBuilder.Valid().WithState(state)), "address.state", CustomerErrorCodes.FieldRequired);

    // TC-R5-019, 020
    [Theory]
    [InlineData("78701")]
    [InlineData("78701-1234")]
    public void Valid_zip_is_accepted(string zip) =>
        Assert.Empty(Run(RequestBuilder.Valid().WithZip(zip)));

    // TC-R5-021 to 024
    [Theory]
    [InlineData("7870")]
    [InlineData("787011")]
    [InlineData("78701-123")]
    [InlineData("78701-12345")]
    [InlineData("78701-")]
    [InlineData("-1234")]
    [InlineData("78701 1234")]
    [InlineData("787011234")]
    [InlineData("78701_1234")]
    [InlineData("7870A")]
    [InlineData("K1A 0B1")]
    [InlineData("\u0667\u0668\u0667\u0660\u0661")] // Arabic-Indic digits
    public void Invalid_zip_shape_is_rejected(string zip) =>
        AssertOnly(Run(RequestBuilder.Valid().WithZip(zip)), "address.zip", CustomerErrorCodes.ZipInvalidFormat);

    // TC-R5-025
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Missing_zip_is_required(string? zip) =>
        AssertOnly(Run(RequestBuilder.Valid().WithZip(zip)), "address.zip", CustomerErrorCodes.FieldRequired);

    // TC-R5-026: no state and ZIP consistency check.
    [Fact]
    public void Mismatched_state_and_zip_is_accepted() =>
        Assert.Empty(Run(RequestBuilder.Valid().WithState("TX").WithZip("10001")));

    // TC-R5-027
    [Fact]
    public void Missing_start_date_is_required() =>
        AssertOnly(Run(RequestBuilder.Valid().WithLivingSince(null)), "address.livingSince", CustomerErrorCodes.FieldRequired);

    // TC-R5-028
    [Fact]
    public void Start_date_equal_to_server_date_is_accepted() =>
        Assert.Empty(Run(RequestBuilder.Valid().WithLivingSince(RequestBuilder.TodayT)));

    // TC-R5-029
    [Fact]
    public void Start_date_one_day_ahead_is_in_the_future() =>
        AssertOnly(
            Run(RequestBuilder.Valid().WithLivingSince(RequestBuilder.TodayT.AddDays(1))),
            "address.livingSince", CustomerErrorCodes.DateInFuture);

    // TC-R5-030
    [Fact]
    public void Start_date_one_day_before_birth_is_rejected_and_equal_to_birth_is_accepted()
    {
        var dob = new DateOnly(1988, 5, 22);
        AssertOnly(
            Run(RequestBuilder.Valid().WithLivingSince(dob.AddDays(-1))),
            "address.livingSince", CustomerErrorCodes.DateBeforeBirth);
        Assert.Empty(Run(RequestBuilder.Valid().WithLivingSince(dob)));
    }

    [Fact]
    public void Missing_date_of_birth_skips_the_birth_check() =>
        Assert.Empty(Run(RequestBuilder.Valid().WithDateOfBirth(null).WithLivingSince(new DateOnly(1900, 1, 1))));

    // TC-R5-031: the server date is the UTC date of the injected clock.
    [Fact]
    public void Server_date_comes_from_the_injected_clock()
    {
        var request = RequestBuilder.Valid().WithLivingSince(new DateOnly(2025, 6, 15));

        var beforeMidnight = new CustomerRequestValidator(new FixedTimeProvider(new DateTimeOffset(2025, 6, 14, 23, 59, 59, TimeSpan.Zero)));
        Assert.Contains(
            new DomainError("address.livingSince", CustomerErrorCodes.DateInFuture), beforeMidnight.Validate(request));

        var onTheDay = new CustomerRequestValidator(new FixedTimeProvider(new DateTimeOffset(2025, 6, 15, 23, 59, 59, TimeSpan.Zero)));
        Assert.DoesNotContain(onTheDay.Validate(request), e => e.Field == "address.livingSince");
    }

    [Fact]
    public void Missing_address_object_reports_every_required_field()
    {
        var fields = Run(RequestBuilder.Valid().WithAddress(null)).Select(e => e.Field).ToArray();
        Assert.Equal(
            ["address.street", "address.city", "address.state", "address.zip", "address.livingSince"], fields);
    }

    [Fact]
    public void Errors_never_hold_the_submitted_value()
    {
        var errors = Run(RequestBuilder.Valid().WithStreet(new string('S', 101)).WithState("ZZ").WithZip("secret-zip"));
        Assert.All(errors, e =>
        {
            Assert.DoesNotContain("secret-zip", e.ToString());
            Assert.DoesNotContain("ZZ", ErrorMessages.MessageFor(e.Code));
        });
    }

    private static CreateCustomerRequest WithText(CreateCustomerRequest request, string which, string? value) =>
        which switch
        {
            "street" => request.WithStreet(value),
            "city" => request.WithCity(value),
            "unit" => request.WithUnit(value),
            _ => throw new ArgumentOutOfRangeException(nameof(which)),
        };
}
