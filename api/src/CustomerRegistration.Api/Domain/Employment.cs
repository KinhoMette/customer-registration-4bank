namespace CustomerRegistration.Api.Domain;

/// <summary>
/// Employment status and details (R7, Q9, D6). Create expects trimmed strings. Employed, part-time,
/// self-employed, and military statuses require employer, job title, and start date. The other statuses
/// reject them (an empty string is a value, so it is rejected too).
/// </summary>
public sealed record Employment
{
    public const int EmployerMaxLength = 100;
    public const int JobTitleMaxLength = 100;

    private Employment(EmploymentStatus status, string? employerName, string? jobTitle, DateOnly? startDate)
    {
        Status = status;
        EmployerName = employerName;
        JobTitle = jobTitle;
        StartDate = startDate;
    }

    public EmploymentStatus Status { get; }
    public string? EmployerName { get; }
    public string? JobTitle { get; }
    public DateOnly? StartDate { get; }

    /// <param name="dateOfBirth">
    /// The submitted date of birth, used only for the "not before birth" rule. It may be null or invalid.
    /// </param>
    public static DomainResult<Employment> Create(
        EmploymentStatus? status, string? employerName, string? jobTitle, DateOnly? startDate,
        DateOnly? dateOfBirth, DateOnly today)
    {
        const string statusField = "employment.status";

        var errors = new List<FieldError>();

        if (status is null)
        {
            errors.Add(new FieldError(statusField, ErrorCodes.FieldRequired));
        }
        else if (!Enum.IsDefined(status.Value))
        {
            errors.Add(new FieldError(statusField, ErrorCodes.EnumInvalid));
        }
        else if (RequiresEmployer(status.Value))
        {
            ValidateText("employment.employerName", employerName, EmployerMaxLength, errors);
            ValidateText("employment.jobTitle", jobTitle, JobTitleMaxLength, errors);
            ValidateStartDate(startDate, dateOfBirth, today, errors);
        }
        else
        {
            if (employerName is not null)
                errors.Add(new FieldError("employment.employerName", ErrorCodes.FieldNotAllowed));
            if (jobTitle is not null)
                errors.Add(new FieldError("employment.jobTitle", ErrorCodes.FieldNotAllowed));
            if (startDate is not null)
                errors.Add(new FieldError("employment.startDate", ErrorCodes.FieldNotAllowed));
        }

        return DomainResult<Employment>.From(
            errors, () => new Employment(status!.Value, employerName, jobTitle, startDate));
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
}
