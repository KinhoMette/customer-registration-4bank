using CustomerRegistration.Api.Customers;
using CustomerRegistration.Api.Customers.Validation;
using CustomerErrorCodes = CustomerRegistration.Api.Domain.Customers.CustomerErrorCodes;
using DomainError = CustomerRegistration.Api.Domain.Common.DomainError;
using CustomerRegistration.Api.Tests.Support;

namespace CustomerRegistration.Api.Tests.Unit.Validation;

// Covers docs/qa/test-plan.md R6 and R7 at unit level. The request goes through the normalizer first.
public class HousingEmploymentRulesTests
{
    private const string Payment = "housing.monthlyPayment";
    private const string Income = "grossAnnualIncome";

    private static List<DomainError> Run(CreateCustomerRequest request, DateOnly? today = null)
    {
        var errors = new List<DomainError>();
        errors.AddRange(DomainSections.HousingEmploymentIncome(
            CustomerRequestNormalizer.Normalize(request), today ?? RequestBuilder.TodayT));
        return errors;
    }

    private static void AssertOnly(List<DomainError> errors, string field, string code) =>
        Assert.Equal([new DomainError(field, code)], errors);

    private static CreateCustomerRequest Housing(HousingStatus? status, decimal? payment) =>
        RequestBuilder.Valid().WithHousing(status, payment);

    private static CreateCustomerRequest Employment(
        EmploymentStatus? status, string? employer = null, string? title = null, DateOnly? start = null) =>
        RequestBuilder.Valid().WithEmployment(status, employer, title, start);

    private static CreateCustomerRequest ValidEmployment(EmploymentStatus status) =>
        Employment(status, "Example Corp", "Analyst", new DateOnly(2021, 6, 1));

    public static TheoryData<EmploymentStatus> EmployedStatuses => new()
    {
        EmploymentStatus.EMPLOYED_FULL_TIME, EmploymentStatus.EMPLOYED_PART_TIME,
        EmploymentStatus.SELF_EMPLOYED, EmploymentStatus.MILITARY,
    };

    public static TheoryData<EmploymentStatus> NotEmployedStatuses => new()
    {
        EmploymentStatus.RETIRED, EmploymentStatus.STUDENT,
        EmploymentStatus.HOMEMAKER, EmploymentStatus.UNEMPLOYED,
    };

    [Fact]
    public void Valid_request_has_no_errors() => Assert.Empty(Run(RequestBuilder.Valid()));

    // ---- R6 housing ----

    // TC-R6-001
    [Theory]
    [InlineData(HousingStatus.OWN_MORTGAGE, 1500.00)]
    [InlineData(HousingStatus.OWN_FREE_AND_CLEAR, null)]
    [InlineData(HousingStatus.RENT, 1850.00)]
    [InlineData(HousingStatus.LIVING_WITH_FAMILY, null)]
    [InlineData(HousingStatus.OTHER, null)]
    public void Each_housing_status_is_accepted_with_a_suitable_payment(HousingStatus status, double? payment) =>
        Assert.Empty(Run(Housing(status, payment is null ? null : (decimal)payment)));

    // TC-R6-002
    [Fact]
    public void Missing_housing_status_is_required()
    {
        AssertOnly(Run(Housing(null, null)), "housing.status", CustomerErrorCodes.FieldRequired);
        AssertOnly(Run(RequestBuilder.Valid().WithHousing((HousingRequest?)null)), "housing.status", CustomerErrorCodes.FieldRequired);
    }

    // TC-R6-023 (the JSON layer rejects lowercase and numeric text). An undefined enum value is enum.invalid.
    [Fact]
    public void Undefined_housing_status_is_enum_invalid() =>
        AssertOnly(Run(Housing((HousingStatus)99, null)), "housing.status", CustomerErrorCodes.EnumInvalid);

    // TC-R6-003 to 006, 012, 020, 021: boundaries for the three statuses that accept a payment.
    [Theory]
    [InlineData(HousingStatus.RENT)]
    [InlineData(HousingStatus.OWN_MORTGAGE)]
    [InlineData(HousingStatus.OTHER)]
    public void Payment_boundaries(HousingStatus status)
    {
        Assert.Empty(Run(Housing(status, 0.01m)));
        Assert.Empty(Run(Housing(status, 100000.00m)));
        Assert.Empty(Run(Housing(status, 1850m)));
        Assert.Empty(Run(Housing(status, 1850.5m)));
        AssertOnly(Run(Housing(status, 100000.01m)), Payment, CustomerErrorCodes.MoneyOutOfRange);
        // TC-R6-022 (inferred): "same range" means 0.00 is rejected for OTHER too.
        AssertOnly(Run(Housing(status, 0m)), Payment, CustomerErrorCodes.MoneyOutOfRange);
        AssertOnly(Run(Housing(status, -0.01m)), Payment, CustomerErrorCodes.MoneyOutOfRange);
        AssertOnly(Run(Housing(status, -1m)), Payment, CustomerErrorCodes.MoneyOutOfRange);
        AssertOnly(Run(Housing(status, 99999999999999999999m)), Payment, CustomerErrorCodes.MoneyOutOfRange);
    }

    // TC-R6-008
    [Theory]
    [InlineData(HousingStatus.RENT)]
    [InlineData(HousingStatus.OWN_MORTGAGE)]
    [InlineData(HousingStatus.OTHER)]
    public void Payment_with_more_than_two_decimals_is_invalid(HousingStatus status)
    {
        AssertOnly(Run(Housing(status, 1850.001m)), Payment, CustomerErrorCodes.MoneyInvalid);
        AssertOnly(Run(Housing(status, 0.001m)), Payment, CustomerErrorCodes.MoneyInvalid);
    }

    // TC-R6-010
    [Theory]
    [InlineData(HousingStatus.RENT)]
    [InlineData(HousingStatus.OWN_MORTGAGE)]
    public void Payment_is_required_for_rent_and_mortgage(HousingStatus status) =>
        AssertOnly(Run(Housing(status, null)), Payment, CustomerErrorCodes.FieldRequired);

    // TC-R6-015, 016, 018: any value, including 0, is rejected.
    [Theory]
    [InlineData(HousingStatus.OWN_FREE_AND_CLEAR, 1000.00)]
    [InlineData(HousingStatus.OWN_FREE_AND_CLEAR, 0.0)]
    [InlineData(HousingStatus.LIVING_WITH_FAMILY, 1000.00)]
    [InlineData(HousingStatus.LIVING_WITH_FAMILY, 0.0)]
    public void Payment_is_not_allowed_for_free_and_clear_or_family(HousingStatus status, double payment) =>
        AssertOnly(Run(Housing(status, (decimal)payment)), Payment, CustomerErrorCodes.FieldNotAllowed);

    // ---- R7 employment ----

    // TC-R7-001, 003, 004
    [Theory]
    [MemberData(nameof(EmployedStatuses))]
    public void Employed_statuses_are_accepted_with_all_three_fields(EmploymentStatus status) =>
        Assert.Empty(Run(ValidEmployment(status)));

    [Theory]
    [MemberData(nameof(NotEmployedStatuses))]
    public void Other_statuses_are_accepted_without_employer_fields(EmploymentStatus status) =>
        Assert.Empty(Run(Employment(status)));

    // TC-R7-002
    [Fact]
    public void Missing_employment_status_is_required()
    {
        AssertOnly(Run(Employment(null)), "employment.status", CustomerErrorCodes.FieldRequired);
        AssertOnly(Run(RequestBuilder.Valid().WithEmployment((EmploymentRequest?)null)), "employment.status", CustomerErrorCodes.FieldRequired);
    }

    [Fact]
    public void Undefined_employment_status_is_enum_invalid() =>
        AssertOnly(Run(Employment((EmploymentStatus)99)), "employment.status", CustomerErrorCodes.EnumInvalid);

    // TC-R7-005, 006, 007, 010: missing, empty, and whitespace-only (trimmed to empty) are required.
    [Theory]
    [MemberData(nameof(EmployedStatuses))]
    public void Employer_title_and_start_date_are_required(EmploymentStatus status)
    {
        var valid = ValidEmployment(status);
        foreach (var value in new string?[] { null, "", "   " })
        {
            AssertOnly(Run(valid.WithEmployerName(value)), "employment.employerName", CustomerErrorCodes.FieldRequired);
            AssertOnly(Run(valid.WithJobTitle(value)), "employment.jobTitle", CustomerErrorCodes.FieldRequired);
        }
        AssertOnly(Run(valid.WithEmploymentStartDate(null)), "employment.startDate", CustomerErrorCodes.FieldRequired);
    }

    // TC-R7-008, 009
    [Fact]
    public void Employer_and_title_length_boundaries()
    {
        var valid = ValidEmployment(EmploymentStatus.EMPLOYED_FULL_TIME);
        Assert.Empty(Run(valid.WithEmployerName("a")));
        Assert.Empty(Run(valid.WithEmployerName(new string('a', 100))));
        Assert.Empty(Run(valid.WithJobTitle("a")));
        Assert.Empty(Run(valid.WithJobTitle(new string('a', 100))));
        AssertOnly(Run(valid.WithEmployerName(new string('a', 101))), "employment.employerName", CustomerErrorCodes.StringTooLong);
        AssertOnly(Run(valid.WithJobTitle(new string('a', 101))), "employment.jobTitle", CustomerErrorCodes.StringTooLong);
    }

    // TC-R7-011, 012, 013
    [Fact]
    public void Employer_text_allows_common_characters_and_trims_but_rejects_control_characters()
    {
        var valid = ValidEmployment(EmploymentStatus.EMPLOYED_FULL_TIME);
        foreach (var name in new[] { "AT&T", "Dell Technologies", "3M", "Ben & Jerry's", "Caf\u00e9 \u00c9clair", "  Example Corp  " })
            Assert.Empty(Run(valid.WithEmployerName(name)));

        AssertOnly(Run(valid.WithEmployerName("Bad\tName")), "employment.employerName", CustomerErrorCodes.StringInvalidCharacters);
        AssertOnly(Run(valid.WithJobTitle("Bad\nTitle")), "employment.jobTitle", CustomerErrorCodes.StringInvalidCharacters);
    }

    // TC-R7-014 to 017, 018 (D6): any value, even an empty string, is rejected. Null is not provided.
    [Theory]
    [MemberData(nameof(NotEmployedStatuses))]
    public void Employer_fields_are_not_allowed_for_non_employed_statuses(EmploymentStatus status)
    {
        AssertOnly(Run(Employment(status, employer: "Example Corp")), "employment.employerName", CustomerErrorCodes.FieldNotAllowed);
        AssertOnly(Run(Employment(status, title: "Analyst")), "employment.jobTitle", CustomerErrorCodes.FieldNotAllowed);
        AssertOnly(Run(Employment(status, start: new DateOnly(2021, 6, 1))), "employment.startDate", CustomerErrorCodes.FieldNotAllowed);
        AssertOnly(Run(Employment(status, employer: "")), "employment.employerName", CustomerErrorCodes.FieldNotAllowed);

        var all = Run(Employment(status, "Example Corp", "Analyst", new DateOnly(2021, 6, 1)));
        Assert.Equal(
            [
                new DomainError("employment.employerName", CustomerErrorCodes.FieldNotAllowed),
                new DomainError("employment.jobTitle", CustomerErrorCodes.FieldNotAllowed),
                new DomainError("employment.startDate", CustomerErrorCodes.FieldNotAllowed),
            ],
            all);
    }

    // TC-R7-019, 020, 021, 023
    [Fact]
    public void Start_date_boundaries()
    {
        var valid = ValidEmployment(EmploymentStatus.EMPLOYED_FULL_TIME);
        var dob = valid.DateOfBirth!.Value;

        Assert.Empty(Run(valid.WithEmploymentStartDate(RequestBuilder.TodayT)));
        AssertOnly(Run(valid.WithEmploymentStartDate(RequestBuilder.TodayT.AddDays(1))), "employment.startDate", CustomerErrorCodes.DateInFuture);
        Assert.Empty(Run(valid.WithEmploymentStartDate(dob)));
        AssertOnly(Run(valid.WithEmploymentStartDate(dob.AddDays(-1))), "employment.startDate", CustomerErrorCodes.DateBeforeBirth);
    }

    [Fact]
    public void Start_date_uses_the_injected_clock_date()
    {
        var valid = ValidEmployment(EmploymentStatus.EMPLOYED_FULL_TIME).WithEmploymentStartDate(new DateOnly(2025, 6, 15));
        AssertOnly(Run(valid, new DateOnly(2025, 6, 14)), "employment.startDate", CustomerErrorCodes.DateInFuture);
        Assert.Empty(Run(valid, new DateOnly(2025, 6, 15)));
    }

    [Fact]
    public void Start_date_birth_check_is_skipped_without_a_date_of_birth()
    {
        var valid = ValidEmployment(EmploymentStatus.EMPLOYED_FULL_TIME)
            .WithDateOfBirth(null).WithEmploymentStartDate(new DateOnly(1900, 1, 1));
        Assert.Empty(Run(valid));
    }

    // ---- R7 income ----

    // TC-R7-024 to 029
    [Theory]
    [InlineData("0")]
    [InlineData("0.00")]
    [InlineData("0.01")]
    [InlineData("115000")]
    [InlineData("115000.5")]
    [InlineData("9999999.99")]
    [InlineData("10000000.00")]
    public void Income_in_range_is_accepted(string value) =>
        Assert.Empty(Run(RequestBuilder.Valid().WithGrossAnnualIncome(decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture))));

    [Theory]
    [MemberData(nameof(EmployedStatuses))]
    [MemberData(nameof(NotEmployedStatuses))]
    public void Zero_income_is_accepted_for_every_status(EmploymentStatus status) =>
        Assert.Empty(Run(
            (RequiresFields(status) ? ValidEmployment(status) : Employment(status)).WithGrossAnnualIncome(0m)));

    private static bool RequiresFields(EmploymentStatus status) => status is
        EmploymentStatus.EMPLOYED_FULL_TIME or EmploymentStatus.EMPLOYED_PART_TIME or
        EmploymentStatus.SELF_EMPLOYED or EmploymentStatus.MILITARY;

    // TC-R7-029
    [Fact]
    public void Missing_income_is_required() =>
        AssertOnly(Run(RequestBuilder.Valid().WithGrossAnnualIncome(null)), Income, CustomerErrorCodes.FieldRequired);

    // TC-R7-026, 032, 035
    [Theory]
    [InlineData("10000000.01")]
    [InlineData("-0.01")]
    [InlineData("-1")]
    [InlineData("99999999999999999999.99")]
    public void Income_outside_the_range_is_out_of_range(string value) =>
        AssertOnly(
            Run(RequestBuilder.Valid().WithGrossAnnualIncome(decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture))),
            Income, CustomerErrorCodes.MoneyOutOfRange);

    // TC-R7-034
    [Theory]
    [InlineData("100.001")]
    [InlineData("0.001")]
    public void Income_with_more_than_two_decimals_is_invalid(string value) =>
        AssertOnly(
            Run(RequestBuilder.Valid().WithGrossAnnualIncome(decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture))),
            Income, CustomerErrorCodes.MoneyInvalid);

    [Fact]
    public void Errors_never_contain_submitted_values()
    {
        var errors = Run(RequestBuilder.Valid()
            .WithGrossAnnualIncome(7654321.099m)
            .WithHousing(HousingStatus.RENT, 4321.099m));

        Assert.Equal(2, errors.Count);
        Assert.All(errors, e =>
        {
            Assert.DoesNotContain("7654321", e.Code + e.Field);
            Assert.DoesNotContain("4321", e.Code);
        });
    }
}
