using CustomerRegistration.Api.Errors;

namespace CustomerRegistration.Api.Customers.Validation;

/// <summary>
/// Housing, employment, and income rules (R6, R7, Q9, Q10, Q11, D6). Expects a normalized request
/// (strings trimmed). Null means "not provided". An empty string in a required field is missing, and
/// in a forbidden field it is a value, so it is rejected (D6). More than two decimals is
/// <c>money.invalid</c>. A value outside the range, including a negative one, is <c>money.out_of_range</c>.
/// Errors never hold the submitted value.
/// </summary>
public static class HousingEmploymentRules
{
    public const int EmployerMaxLength = 100;
    public const int JobTitleMaxLength = 100;

    public const decimal HousingPaymentMin = 0.01m;
    public const decimal HousingPaymentMax = 100_000.00m;
    public const decimal IncomeMin = 0m;
    public const decimal IncomeMax = 10_000_000.00m;

    public static void Validate(CreateCustomerRequest request, DateOnly today, List<FieldError> errors)
    {
        ValidateHousing(request.Housing, errors);
        ValidateEmployment(request.Employment, request.DateOfBirth, today, errors);
        ValidateMoney("grossAnnualIncome", request.GrossAnnualIncome, required: true, IncomeMin, IncomeMax, errors);
    }

    private static void ValidateHousing(HousingRequest? housing, List<FieldError> errors)
    {
        const string statusField = "housing.status";
        const string paymentField = "housing.monthlyPayment";

        var status = housing?.Status;
        if (status is null)
        {
            errors.Add(new FieldError(statusField, ErrorCodes.FieldRequired));
            return;
        }

        if (!Enum.IsDefined(status.Value))
        {
            errors.Add(new FieldError(statusField, ErrorCodes.EnumInvalid));
            return;
        }

        var payment = housing!.MonthlyPayment;
        switch (status.Value)
        {
            case HousingStatus.RENT:
            case HousingStatus.OWN_MORTGAGE:
                ValidateMoney(paymentField, payment, required: true, HousingPaymentMin, HousingPaymentMax, errors);
                break;
            case HousingStatus.OWN_FREE_AND_CLEAR:
            case HousingStatus.LIVING_WITH_FAMILY:
                // Any value, including 0, is rejected. Only null means "not provided".
                if (payment is not null) errors.Add(new FieldError(paymentField, ErrorCodes.FieldNotAllowed));
                break;
            case HousingStatus.OTHER:
                ValidateMoney(paymentField, payment, required: false, HousingPaymentMin, HousingPaymentMax, errors);
                break;
        }
    }

    private static void ValidateEmployment(
        EmploymentRequest? employment, DateOnly? dateOfBirth, DateOnly today, List<FieldError> errors)
    {
        const string statusField = "employment.status";

        var status = employment?.Status;
        if (status is null)
        {
            errors.Add(new FieldError(statusField, ErrorCodes.FieldRequired));
            return;
        }

        if (!Enum.IsDefined(status.Value))
        {
            errors.Add(new FieldError(statusField, ErrorCodes.EnumInvalid));
            return;
        }

        if (RequiresEmployer(status.Value))
        {
            ValidateText("employment.employerName", employment!.EmployerName, EmployerMaxLength, errors);
            ValidateText("employment.jobTitle", employment.JobTitle, JobTitleMaxLength, errors);
            ValidateStartDate(employment.StartDate, dateOfBirth, today, errors);
        }
        else
        {
            if (employment!.EmployerName is not null)
                errors.Add(new FieldError("employment.employerName", ErrorCodes.FieldNotAllowed));
            if (employment.JobTitle is not null)
                errors.Add(new FieldError("employment.jobTitle", ErrorCodes.FieldNotAllowed));
            if (employment.StartDate is not null)
                errors.Add(new FieldError("employment.startDate", ErrorCodes.FieldNotAllowed));
        }
    }

    private static bool RequiresEmployer(EmploymentStatus status) => status is
        EmploymentStatus.EMPLOYED_FULL_TIME or EmploymentStatus.EMPLOYED_PART_TIME or
        EmploymentStatus.SELF_EMPLOYED or EmploymentStatus.MILITARY;

    // Required text. Null or empty is missing. Only control characters are rejected (same as address text).
    private static void ValidateText(string field, string? value, int maxLength, List<FieldError> errors)
    {
        if (string.IsNullOrEmpty(value))
        {
            errors.Add(new FieldError(field, ErrorCodes.FieldRequired));
            return;
        }

        if (value.Any(char.IsControl))
        {
            errors.Add(new FieldError(field, ErrorCodes.StringInvalidCharacters));
            return;
        }

        if (value.Length > maxLength) errors.Add(new FieldError(field, ErrorCodes.StringTooLong));
    }

    // Future is rejected. Equal to today is accepted. Before the date of birth is rejected, equal is
    // accepted (inferred). Without a date of birth the birth check is skipped.
    private static void ValidateStartDate(
        DateOnly? startDate, DateOnly? dateOfBirth, DateOnly today, List<FieldError> errors)
    {
        const string field = "employment.startDate";

        if (startDate is null)
        {
            errors.Add(new FieldError(field, ErrorCodes.FieldRequired));
            return;
        }

        if (startDate.Value > today)
            errors.Add(new FieldError(field, ErrorCodes.DateInFuture));
        else if (dateOfBirth is not null && startDate.Value < dateOfBirth.Value)
            errors.Add(new FieldError(field, ErrorCodes.DateBeforeBirth));
    }

    private static void ValidateMoney(
        string field, decimal? value, bool required, decimal min, decimal max, List<FieldError> errors)
    {
        if (value is null)
        {
            if (required) errors.Add(new FieldError(field, ErrorCodes.FieldRequired));
            return;
        }

        if (decimal.Round(value.Value, 2) != value.Value)
        {
            errors.Add(new FieldError(field, ErrorCodes.MoneyInvalid));
            return;
        }

        if (value.Value < min || value.Value > max)
            errors.Add(new FieldError(field, ErrorCodes.MoneyOutOfRange));
    }
}
