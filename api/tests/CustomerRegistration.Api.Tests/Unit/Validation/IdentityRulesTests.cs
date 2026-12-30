using CustomerRegistration.Api.Customers;
using CustomerRegistration.Api.Customers.Validation;
using CustomerErrorCodes = CustomerRegistration.Api.Domain.Customers.CustomerErrorCodes;
using DomainError = CustomerRegistration.Api.Domain.Common.DomainError;
using CustomerRegistration.Api.Tests.Support;

namespace CustomerRegistration.Api.Tests.Unit.Validation;

// Covers docs/qa/test-plan.md R3 (TC-R3-001 to TC-R3-052) at unit level, with the fixed clock T = 2025-06-15.
public class IdentityRulesTests
{
    private static List<DomainError> Run(CreateCustomerRequest request, DateOnly? today = null)
    {
        var errors = new List<DomainError>();
        errors.AddRange(DomainSections.Identity(request, today ?? RequestBuilder.TodayT));
        return errors;
    }

    private static void AssertOnly(List<DomainError> errors, string field, string code) =>
        Assert.Equal([new DomainError(field, code)], errors);

    private static string Letters(int count) => new('a', count);

    [Fact]
    public void Valid_request_has_no_identity_errors() =>
        Assert.Empty(Run(RequestBuilder.Valid()));

    [Fact]
    public void Missing_name_object_reports_both_required_parts()
    {
        var errors = Run(RequestBuilder.Valid() with { Name = null });
        Assert.Equal(
            [new DomainError("name.givenName", CustomerErrorCodes.FieldRequired),
             new DomainError("name.familyName", CustomerErrorCodes.FieldRequired)],
            errors);
    }

    // TC-R3-001, TC-R3-002
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Given_and_family_name_missing_or_empty_are_required(string? value)
    {
        AssertOnly(Run(RequestBuilder.Valid().WithGivenName(value)), "name.givenName", CustomerErrorCodes.FieldRequired);
        AssertOnly(Run(RequestBuilder.Valid().WithFamilyName(value)), "name.familyName", CustomerErrorCodes.FieldRequired);
    }

    [Fact]
    public void Whitespace_only_name_is_required_after_normalization()
    {
        var normalized = CustomerRequestNormalizer.Normalize(RequestBuilder.Valid().WithGivenName("   "));
        AssertOnly(Run(normalized), "name.givenName", CustomerErrorCodes.FieldRequired);
    }

    // TC-R3-003, TC-R3-004
    [Fact]
    public void Omitted_middle_name_and_suffix_are_accepted() =>
        Assert.Empty(Run(RequestBuilder.Valid().WithName(middleName: null, suffix: null)));

    // TC-R3-008 (D6): empty optional string is rejected.
    [Fact]
    public void Empty_middle_name_and_suffix_are_rejected()
    {
        AssertOnly(Run(RequestBuilder.Valid().WithMiddleName("")), "name.middleName", CustomerErrorCodes.StringEmpty);
        AssertOnly(Run(RequestBuilder.Valid().WithSuffix("")), "name.suffix", CustomerErrorCodes.StringEmpty);
    }

    // TC-R3-005, 006, 007, 009, 010
    [Theory]
    [InlineData(1, true)]
    [InlineData(50, true)]
    [InlineData(51, false)]
    public void Name_parts_accept_1_to_50_characters(int length, bool accepted)
    {
        var value = Letters(length);
        var requests = new (CreateCustomerRequest Request, string Field)[]
        {
            (RequestBuilder.Valid().WithGivenName(value), "name.givenName"),
            (RequestBuilder.Valid().WithMiddleName(value), "name.middleName"),
            (RequestBuilder.Valid().WithFamilyName(value), "name.familyName"),
        };
        foreach (var (request, field) in requests)
        {
            var errors = Run(request);
            if (accepted) Assert.Empty(errors);
            else AssertOnly(errors, field, CustomerErrorCodes.StringTooLong);
        }
    }

    // TC-R3-011, TC-R3-012: length is counted after trim.
    [Fact]
    public void Length_is_counted_after_trim()
    {
        var ok = CustomerRequestNormalizer.Normalize(RequestBuilder.Valid().WithGivenName(" " + Letters(50) + " "));
        Assert.Empty(Run(ok));
        Assert.Equal(50, ok.Name!.GivenName!.Length);

        var tooLong = CustomerRequestNormalizer.Normalize(RequestBuilder.Valid().WithGivenName(" " + Letters(51) + " "));
        AssertOnly(Run(tooLong), "name.givenName", CustomerErrorCodes.StringTooLong);
    }

    // TC-R3-013, 014, 015, 016, 020, 022
    [Theory]
    [InlineData("JosÃ©")]
    [InlineData("ZoÃ«")]
    [InlineData("Åukasz")]
    [InlineData("MÃ¼ller")]
    [InlineData("O'Brien")]
    [InlineData("Anne-Marie")]
    [InlineData("St. John")]
    [InlineData("De La Cruz")]
    [InlineData("æŽ")]
    [InlineData("Ð”Ð¼Ð¸Ñ‚Ñ€Ð¸Ð¹")]
    public void Letters_apostrophe_hyphen_period_and_space_are_accepted(string value) =>
        Assert.Empty(Run(RequestBuilder.Valid().WithGivenName(value)));

    // TC-R3-014, D11: the typographic apostrophe is normalized first, then accepted.
    [Fact]
    public void Typographic_apostrophe_is_accepted_after_normalization()
    {
        var normalized = CustomerRequestNormalizer.Normalize(RequestBuilder.Valid().WithFamilyName("O\u2019Brien"));
        Assert.Equal("O'Brien", normalized.Name!.FamilyName);
        Assert.Empty(Run(normalized));
    }

    // TC-R3-017, 018, 019
    [Theory]
    [InlineData("Mich4el")]
    [InlineData("Mike_")]
    [InlineData("Mike@")]
    [InlineData("Mike#")]
    [InlineData("Mike/")]
    [InlineData("<script>")]
    [InlineData("Mike\t")]
    [InlineData("Mi\nke")]
    [InlineData("Mi\0ke")]
    [InlineData("MikeðŸ˜€")]
    public void Digits_symbols_emoji_and_control_characters_are_rejected(string value) =>
        AssertOnly(Run(RequestBuilder.Valid().WithGivenName(value)), "name.givenName", CustomerErrorCodes.StringInvalidCharacters);

    // TC-R3-025 (D11): a part needs at least one letter.
    [Theory]
    [InlineData("-")]
    [InlineData("'")]
    [InlineData(".")]
    [InlineData(" - ")]
    public void Punctuation_only_name_is_rejected(string value) =>
        AssertOnly(Run(RequestBuilder.Valid().WithFamilyName(value)), "name.familyName", CustomerErrorCodes.StringInvalidCharacters);

    // TC-R3-022, 023, 024
    [Theory]
    [InlineData("Jr.")]
    [InlineData("III")]
    [InlineData("Sr.")]
    public void Common_suffixes_are_accepted(string value) =>
        Assert.Empty(Run(RequestBuilder.Valid().WithSuffix(value)));

    [Fact]
    public void Suffix_accepts_10_characters_and_rejects_11()
    {
        Assert.Empty(Run(RequestBuilder.Valid().WithSuffix(Letters(10))));
        AssertOnly(Run(RequestBuilder.Valid().WithSuffix(Letters(11))), "name.suffix", CustomerErrorCodes.StringTooLong);
    }

    [Fact]
    public void Suffix_with_digits_is_rejected() =>
        AssertOnly(Run(RequestBuilder.Valid().WithSuffix("3rd")), "name.suffix", CustomerErrorCodes.StringInvalidCharacters);

    // TC-R3-026, 027
    [Theory]
    [InlineData(1988, 5, 22)]
    [InlineData(2000, 2, 29)]
    public void Valid_dates_of_birth_are_accepted(int y, int m, int d) =>
        Assert.Empty(Run(RequestBuilder.Valid().WithDateOfBirth(new DateOnly(y, m, d))));

    // TC-R3-028 to TC-R3-030: DateOnly cannot hold an impossible date. The calendar check is done by
    // JSON binding (see pending items). This test documents that the type itself refuses such dates.
    [Theory]
    [InlineData(1900, 2, 29)]
    [InlineData(2001, 2, 29)]
    [InlineData(1988, 2, 30)]
    [InlineData(1988, 4, 31)]
    [InlineData(1988, 13, 1)]
    [InlineData(1988, 0, 10)]
    [InlineData(1988, 1, 0)]
    [InlineData(1988, 6, 31)]
    [InlineData(0, 1, 1)]
    [InlineData(10000, 1, 1)]
    public void Impossible_dates_cannot_reach_the_validator(int y, int m, int d) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new DateOnly(y, m, d));

    // TC-R3-032
    [Fact]
    public void Missing_date_of_birth_is_required() =>
        AssertOnly(Run(RequestBuilder.Valid().WithDateOfBirth(null)), "dateOfBirth", CustomerErrorCodes.FieldRequired);

    // TC-R3-033: year 0001 is a real date and fails the age rule.
    [Fact]
    public void Year_0001_is_too_old() =>
        AssertOnly(Run(RequestBuilder.Valid().WithDateOfBirth(new DateOnly(1, 1, 1))), "dateOfBirth", CustomerErrorCodes.DobTooOld);

    // TC-R3-034
    [Fact]
    public void Tomorrow_is_in_the_future_and_today_is_too_young()
    {
        AssertOnly(Run(RequestBuilder.Valid().WithDateOfBirth(new DateOnly(2025, 6, 16))), "dateOfBirth", CustomerErrorCodes.DateInFuture);
        AssertOnly(Run(RequestBuilder.Valid().WithDateOfBirth(new DateOnly(2025, 6, 15))), "dateOfBirth", CustomerErrorCodes.DobTooYoung);
    }

    // TC-R3-035, 036, 037
    [Theory]
    [InlineData(2007, 6, 14, true)]
    [InlineData(2007, 6, 15, true)]
    [InlineData(2007, 6, 16, false)]
    public void Age_18_boundary(int y, int m, int d, bool accepted)
    {
        var errors = Run(RequestBuilder.Valid().WithDateOfBirth(new DateOnly(y, m, d)));
        if (accepted) Assert.Empty(errors);
        else AssertOnly(errors, "dateOfBirth", CustomerErrorCodes.DobTooYoung);
    }

    // TC-R3-040, 041 (D1: 121 or more is rejected, 120 years and days is accepted)
    [Theory]
    [InlineData(1904, 6, 15, false)]
    [InlineData(1904, 6, 16, true)]
    [InlineData(1905, 6, 15, true)]
    [InlineData(1905, 6, 16, true)]
    public void Age_120_boundary(int y, int m, int d, bool accepted)
    {
        var errors = Run(RequestBuilder.Valid().WithDateOfBirth(new DateOnly(y, m, d)));
        if (accepted) Assert.Empty(errors);
        else AssertOnly(errors, "dateOfBirth", CustomerErrorCodes.DobTooOld);
    }

    // TC-R3-042 (D1): a 02/29 birthday is on 02/28 in non-leap years.
    [Theory]
    [InlineData(2026, 2, 27, false)]
    [InlineData(2026, 2, 28, true)]
    [InlineData(2026, 3, 1, true)]
    public void Leap_day_birthday_counts_on_feb_28_in_non_leap_years(int y, int m, int d, bool accepted)
    {
        var errors = Run(RequestBuilder.Valid().WithDateOfBirth(new DateOnly(2008, 2, 29)), new DateOnly(y, m, d));
        if (accepted) Assert.Empty(errors);
        else AssertOnly(errors, "dateOfBirth", CustomerErrorCodes.DobTooYoung);
    }

    [Fact]
    public void Leap_day_birthday_counts_on_feb_29_in_leap_years() =>
        Assert.Empty(Run(RequestBuilder.Valid().WithDateOfBirth(new DateOnly(2008, 2, 29)), new DateOnly(2044, 2, 29)));

    // TC-R3-038: the server UTC date decides, not the time of day. Runs through the validator and its clock.
    [Fact]
    public void Server_utc_date_decides_the_age()
    {
        var request = RequestBuilder.Valid().WithDateOfBirth(new DateOnly(2007, 6, 15));

        var before = new CustomerRequestValidator(new FixedTimeProvider(new DateTimeOffset(2025, 6, 14, 23, 59, 59, TimeSpan.Zero)));
        AssertOnly([.. before.Validate(request)], "dateOfBirth", CustomerErrorCodes.DobTooYoung);

        var after = new CustomerRequestValidator(new FixedTimeProvider(RequestBuilder.ClockT));
        Assert.Empty(after.Validate(request));
    }

    // TC-R3-039: the offset of the clock value does not move the UTC date.
    [Fact]
    public void Clock_with_a_local_offset_is_converted_to_utc()
    {
        var request = RequestBuilder.Valid().WithDateOfBirth(new DateOnly(2007, 6, 15));
        var validator = new CustomerRequestValidator(
            new FixedTimeProvider(new DateTimeOffset(2025, 6, 15, 10, 0, 0, TimeSpan.FromHours(14))));
        AssertOnly([.. validator.Validate(request)], "dateOfBirth", CustomerErrorCodes.DobTooYoung);
    }

    // TC-R3-043, 044
    [Fact]
    public void Valid_ssn_is_accepted_and_missing_ssn_is_required()
    {
        Assert.Empty(Run(RequestBuilder.Valid().WithSsn(RequestBuilder.ValidSsn)));
        AssertOnly(Run(RequestBuilder.Valid().WithSsn(null)), "ssn", CustomerErrorCodes.FieldRequired);
        AssertOnly(Run(RequestBuilder.Valid().WithSsn("")), "ssn", CustomerErrorCodes.FieldRequired);
    }

    // TC-R3-045 to TC-R3-049
    [Theory]
    [InlineData("000-12-3456")]
    [InlineData("666-12-3456")]
    [InlineData("123-00-4567")]
    [InlineData("123-45-0000")]
    [InlineData("000-00-0000")]
    public void Unissuable_ssn_numbers_are_rejected(string ssn) =>
        AssertOnly(Run(RequestBuilder.Valid().WithSsn(ssn)), "ssn", CustomerErrorCodes.SsnInvalidNumber);

    [Theory]
    [InlineData("665-12-3456")]
    [InlineData("667-12-3456")]
    [InlineData("001-12-3456")]
    [InlineData("899-12-3456")]
    [InlineData("900-12-3456")]
    [InlineData("999-12-3456")]
    [InlineData("123-01-4567")]
    [InlineData("123-45-0001")]
    public void Neighbors_and_area_range_edges_are_accepted(string ssn) =>
        Assert.Empty(Run(RequestBuilder.Valid().WithSsn(ssn)));

    // TC-R3-050, 051, 052
    [Theory]
    [InlineData("123456789")]
    [InlineData("123-456-789")]
    [InlineData("12-345-6789")]
    [InlineData("123 45 6789")]
    [InlineData("123-45-678")]
    [InlineData("123-45-67890")]
    [InlineData("ABC-DE-FGHI")]
    [InlineData("123\u201345\u20136789")]
    [InlineData("ï¼‘ï¼’ï¼“-ï¼”ï¼•-ï¼–ï¼—ï¼˜ï¼™")]
    [InlineData("123-45-6789\n")]
    [InlineData(" 123-45-6789")]
    [InlineData("123-45-6789 ")]
    public void Wrong_ssn_shapes_are_rejected(string ssn) =>
        AssertOnly(Run(RequestBuilder.Valid().WithSsn(ssn)), "ssn", CustomerErrorCodes.SsnInvalidFormat);

    [Fact]
    public void Normalizer_trims_ssn_before_validation()
    {
        var normalized = CustomerRequestNormalizer.Normalize(RequestBuilder.Valid().WithSsn(" 987-65-4321\n"));
        Assert.Empty(Run(normalized));
    }

    [Fact]
    public void Errors_never_carry_submitted_values()
    {
        var errors = Run(RequestBuilder.Valid().WithSsn("123456789").WithGivenName("Mich4el"));
        Assert.All(errors, e =>
        {
            Assert.DoesNotContain("123456789", e.Field + e.Code);
            Assert.DoesNotContain("Mich4el", e.Field + e.Code);
        });
    }
}
