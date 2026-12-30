using CustomerRegistration.Api.Errors;
using CustomerRegistration.Api.Customers;
using CustomerRegistration.Api.Customers.Validation;
using CustomerErrorCodes = CustomerRegistration.Api.Domain.Customers.CustomerErrorCodes;
using DomainError = CustomerRegistration.Api.Domain.Common.DomainError;
using CustomerRegistration.Api.Tests.Support;

namespace CustomerRegistration.Api.Tests.Unit.Validation;

// Covers docs/qa/test-plan.md R8 at unit level. The request goes through the normalizer first.
// All ID numbers are fictitious.
public class GovernmentIdRulesTests
{
    private const string Type = "governmentId.type";
    private const string Number = "governmentId.number";
    private const string Authority = "governmentId.issuingAuthority";
    private const string Expiration = "governmentId.expirationDate";

    private static List<DomainError> Run(CreateCustomerRequest request, DateOnly? today = null)
    {
        var errors = new List<DomainError>();
        errors.AddRange(DomainSections.GovernmentId(
            CustomerRequestNormalizer.Normalize(request), today ?? RequestBuilder.TodayT));
        return errors;
    }

    private static void AssertOnly(List<DomainError> errors, string field, string code) =>
        Assert.Equal([new DomainError(field, code)], errors);

    private static CreateCustomerRequest Id(GovernmentIdType type, string? authority) =>
        RequestBuilder.Valid().WithIdType(type).WithIdAuthority(authority);

    [Fact]
    public void Valid_request_has_no_errors() => Assert.Empty(Run(RequestBuilder.Valid()));

    // TC-R8-001
    [Theory]
    [InlineData(GovernmentIdType.DRIVERS_LICENSE, "TX")]
    [InlineData(GovernmentIdType.STATE_ID, "CA")]
    [InlineData(GovernmentIdType.US_PASSPORT, "US")]
    [InlineData(GovernmentIdType.FOREIGN_PASSPORT, "MX")]
    [InlineData(GovernmentIdType.PERMANENT_RESIDENT_CARD, "US")]
    [InlineData(GovernmentIdType.MILITARY_ID, "US")]
    public void Each_type_is_accepted_with_a_valid_authority(GovernmentIdType type, string authority) =>
        Assert.Empty(Run(Id(type, authority)));

    // TC-R8-002 (the JSON layer rejects text values; here missing and undefined values)
    [Fact]
    public void Missing_type_is_required_and_undefined_type_is_enum_invalid()
    {
        AssertOnly(Run(RequestBuilder.Valid().WithIdType(null)), Type, CustomerErrorCodes.FieldRequired);
        AssertOnly(Run(RequestBuilder.Valid().WithIdType((GovernmentIdType)99)), Type, CustomerErrorCodes.EnumInvalid);
    }

    [Fact]
    public void Missing_government_id_reports_all_four_fields_as_required()
    {
        var errors = Run(RequestBuilder.Valid().WithGovernmentId(null));

        Assert.Equal(
            [
                new DomainError(Type, CustomerErrorCodes.FieldRequired),
                new DomainError(Number, CustomerErrorCodes.FieldRequired),
                new DomainError(Authority, CustomerErrorCodes.FieldRequired),
                new DomainError(Expiration, CustomerErrorCodes.FieldRequired),
            ],
            errors);
    }

    // TC-R8-003 to 006
    [Theory]
    [InlineData("AB12", true)]
    [InlineData("ABC", false)]
    [InlineData("123456789012345678901234567890", true)]
    [InlineData("1234567890123456789012345678901", false)]
    public void Id_number_length_boundaries(string number, bool accepted)
    {
        var errors = Run(RequestBuilder.Valid().WithIdNumber(number));

        if (accepted) Assert.Empty(errors);
        else AssertOnly(errors, Number, CustomerErrorCodes.IdNumberInvalid);
    }

    // TC-R8-007, TC-R8-010 (decided: ASCII letters and digits only, per the contract pattern)
    [Theory]
    [InlineData("DL-0000001")]
    [InlineData("DL/0000001")]
    [InlineData("DL#00001")]
    [InlineData("ÅÅÅÅ1234")]
    [InlineData("١٢٣٤٥٦")]
    public void Id_number_with_symbols_or_non_ascii_characters_is_rejected(string number) =>
        AssertOnly(Run(RequestBuilder.Valid().WithIdNumber(number)), Number, CustomerErrorCodes.IdNumberInvalid);

    // TC-R8-008
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Missing_or_empty_id_number_is_required(string? number) =>
        AssertOnly(Run(RequestBuilder.Valid().WithIdNumber(number)), Number, CustomerErrorCodes.FieldRequired);

    // TC-R8-009: digits, letters, mixed and lowercase letters pass. The normalizer uppercases first.
    [Theory]
    [InlineData("00000000")]
    [InlineData("ABCDEFGH")]
    [InlineData("A1B2C3D4")]
    [InlineData("a1b2c3d4")]
    [InlineData("dl 0000001")]
    public void Id_number_letters_digits_and_lowercase_are_accepted(string number) =>
        Assert.Empty(Run(RequestBuilder.Valid().WithIdNumber(number)));

    // TC-R8-011, 012, 015
    [Theory]
    [InlineData(GovernmentIdType.DRIVERS_LICENSE, "TX")]
    [InlineData(GovernmentIdType.STATE_ID, "CA")]
    [InlineData(GovernmentIdType.STATE_ID, "DC")]
    public void State_issued_types_accept_a_state_or_dc(GovernmentIdType type, string authority) =>
        Assert.Empty(Run(Id(type, authority)));

    [Fact]
    public void Drivers_license_accepts_all_fifty_states_and_dc()
    {
        Assert.Equal(51, CustomerRegistration.Api.Domain.Customers.ValueObjects.UsState.Codes.Count);
        foreach (var state in CustomerRegistration.Api.Domain.Customers.ValueObjects.UsState.Codes)
            Assert.Empty(Run(Id(GovernmentIdType.DRIVERS_LICENSE, state)));
    }

    // TC-R8-013, 014
    [Theory]
    [InlineData(GovernmentIdType.DRIVERS_LICENSE, "US")]
    [InlineData(GovernmentIdType.DRIVERS_LICENSE, "XX")]
    [InlineData(GovernmentIdType.DRIVERS_LICENSE, "tx")]
    [InlineData(GovernmentIdType.DRIVERS_LICENSE, "Texas")]
    [InlineData(GovernmentIdType.DRIVERS_LICENSE, "PR")]
    [InlineData(GovernmentIdType.STATE_ID, "MX")]
    public void State_issued_types_reject_other_authorities(GovernmentIdType type, string authority) =>
        AssertOnly(Run(Id(type, authority)), Authority, CustomerErrorCodes.IdIssuingAuthorityInvalid);

    // TC-R8-014, 019, 022: missing authority
    [Theory]
    [InlineData(GovernmentIdType.DRIVERS_LICENSE)]
    [InlineData(GovernmentIdType.US_PASSPORT)]
    [InlineData(GovernmentIdType.FOREIGN_PASSPORT)]
    public void Missing_or_empty_authority_is_required(GovernmentIdType type)
    {
        AssertOnly(Run(Id(type, null)), Authority, CustomerErrorCodes.FieldRequired);
        AssertOnly(Run(Id(type, "")), Authority, CustomerErrorCodes.FieldRequired);
    }

    // TC-R8-019
    [Theory]
    [InlineData(GovernmentIdType.US_PASSPORT, "TX")]
    [InlineData(GovernmentIdType.US_PASSPORT, "MX")]
    [InlineData(GovernmentIdType.PERMANENT_RESIDENT_CARD, "us")]
    [InlineData(GovernmentIdType.MILITARY_ID, "TX")]
    public void Us_types_reject_anything_but_us(GovernmentIdType type, string authority) =>
        AssertOnly(Run(Id(type, authority)), Authority, CustomerErrorCodes.IdIssuingAuthorityInvalid);

    // TC-R8-020
    [Theory]
    [InlineData("MX")]
    [InlineData("CA")]
    [InlineData("GB")]
    public void Foreign_passport_accepts_other_country_codes(string authority) =>
        Assert.Empty(Run(Id(GovernmentIdType.FOREIGN_PASSPORT, authority)));

    // TC-R8-021, 022, 023, 024 (D12: must be an assigned ISO 3166-1 alpha-2 code)
    [Theory]
    [InlineData("US")]
    [InlineData("mx")]
    [InlineData("M")]
    [InlineData("MEX")]
    [InlineData("M1")]
    [InlineData("ZZ")]
    [InlineData("XX")]
    [InlineData("AA")]
    [InlineData("TX")]
    public void Foreign_passport_rejects_us_malformed_and_unassigned_codes(string authority) =>
        AssertOnly(Run(Id(GovernmentIdType.FOREIGN_PASSPORT, authority)), Authority, CustomerErrorCodes.IdIssuingAuthorityInvalid);

    [Fact]
    public void Invalid_type_skips_the_authority_type_check()
    {
        var errors = Run(RequestBuilder.Valid().WithIdType((GovernmentIdType)99).WithIdAuthority("ZZ"));

        AssertOnly(errors, Type, CustomerErrorCodes.EnumInvalid);
    }

    // TC-R8-025
    [Fact]
    public void Missing_expiration_is_required() =>
        AssertOnly(Run(RequestBuilder.Valid().WithIdExpiration(null)), Expiration, CustomerErrorCodes.FieldRequired);

    // TC-R8-028 to 030
    [Fact]
    public void Expiration_on_server_date_is_accepted_and_one_day_before_is_expired()
    {
        var today = RequestBuilder.TodayT;

        Assert.Empty(Run(RequestBuilder.Valid().WithIdExpiration(today)));
        Assert.Empty(Run(RequestBuilder.Valid().WithIdExpiration(today.AddDays(1))));
        AssertOnly(Run(RequestBuilder.Valid().WithIdExpiration(today.AddDays(-1))), Expiration, CustomerErrorCodes.IdExpired);
    }

    // TC-R8-031: the server date is the UTC date of the injected clock.
    [Fact]
    public void Server_date_comes_from_the_clock_and_rolls_over_at_midnight_utc()
    {
        var expiration = new DateOnly(2025, 6, 15);
        var request = RequestBuilder.Valid().WithIdExpiration(expiration);

        var lastSecond = new FixedTimeProvider(new DateTimeOffset(2025, 6, 15, 23, 59, 59, TimeSpan.Zero));
        var nextDay = new FixedTimeProvider(new DateTimeOffset(2025, 6, 16, 0, 0, 0, TimeSpan.Zero));

        Assert.DoesNotContain(new CustomerRequestValidator(lastSecond).Validate(
            CustomerRequestNormalizer.Normalize(request)), e => e.Field == Expiration);
        Assert.Contains(new DomainError(Expiration, CustomerErrorCodes.IdExpired), new CustomerRequestValidator(nextDay).Validate(
            CustomerRequestNormalizer.Normalize(request)));
    }

    // D12: at most 20 years after the server date.
    [Fact]
    public void Expiration_more_than_twenty_years_ahead_is_too_far()
    {
        var limit = RequestBuilder.TodayT.AddYears(20);

        Assert.Empty(Run(RequestBuilder.Valid().WithIdExpiration(limit)));
        AssertOnly(Run(RequestBuilder.Valid().WithIdExpiration(limit.AddDays(1))), Expiration, CustomerErrorCodes.IdExpirationTooFar);
        AssertOnly(Run(RequestBuilder.Valid().WithIdExpiration(new DateOnly(9999, 12, 31))), Expiration, CustomerErrorCodes.IdExpirationTooFar);
    }

    [Fact]
    public void Errors_never_hold_the_submitted_values()
    {
        var request = RequestBuilder.Valid().WithIdNumber("SECRET-ID-99").WithIdAuthority("SENTINEL");

        foreach (var error in Run(request))
        {
            Assert.DoesNotContain("SECRET", error.Code + ErrorMessages.MessageFor(error.Code), StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("SENTINEL", error.Code + ErrorMessages.MessageFor(error.Code), StringComparison.OrdinalIgnoreCase);
        }
    }
}
