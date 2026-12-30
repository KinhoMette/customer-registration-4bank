using CustomerRegistration.Api.Domain.Common;
using CustomerRegistration.Api.Domain.Customers;

namespace CustomerRegistration.Api.Domain.Customers.ValueObjects;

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

    public override string ToString() =>
        EmployerName is null ? Status.ToString() : $"{Status}, {JobTitle} at {EmployerName}";

    /// <param name="dateOfBirth">
    /// The submitted date of birth, used only for the "not before birth" rule. It may be null or invalid.
    /// </param>
    public static DomainResult<Employment> Create(
        EmploymentStatus? status, string? employerName, string? jobTitle, DateOnly? startDate,
        DateOnly? dateOfBirth, DateOnly today)
    {
        const string statusField = "employment.status";

        var errors = new List<DomainError>();

        if (status is null)
        {
            errors.Add(new DomainError(statusField, CustomerErrorCodes.FieldRequired));
        }
        else if (!Enum.IsDefined(status.Value))
        {
            errors.Add(new DomainError(statusField, CustomerErrorCodes.EnumInvalid));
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
                errors.Add(new DomainError("employment.employerName", CustomerErrorCodes.FieldNotAllowed));
            if (jobTitle is not null)
                errors.Add(new DomainError("employment.jobTitle", CustomerErrorCodes.FieldNotAllowed));
            if (startDate is not null)
                errors.Add(new DomainError("employment.startDate", CustomerErrorCodes.FieldNotAllowed));
        }

        return DomainResult<Employment>.From(
            errors, () => new Employment(status!.Value, employerName, jobTitle, startDate));
    }

    private static bool RequiresEmployer(EmploymentStatus status) => status is
        EmploymentStatus.EMPLOYED_FULL_TIME or EmploymentStatus.EMPLOYED_PART_TIME or
        EmploymentStatus.SELF_EMPLOYED or EmploymentStatus.MILITARY;

    // Required text. Null or empty is missing. Only control characters are rejected (same as address text).
    private static void ValidateText(string field, string? value, int maxLength, List<DomainError> errors)
    {
        if (string.IsNullOrEmpty(value))
        {
            errors.Add(new DomainError(field, CustomerErrorCodes.FieldRequired));
            return;
        }

        if (value.Any(char.IsControl))
        {
            errors.Add(new DomainError(field, CustomerErrorCodes.StringInvalidCharacters));
            return;
        }

        if (value.Length > maxLength) errors.Add(new DomainError(field, CustomerErrorCodes.StringTooLong));
    }

    // Future is rejected. Equal to today is accepted. Before the date of birth is rejected, equal is
    // accepted (inferred). Without a date of birth the birth check is skipped.
    private static void ValidateStartDate(
        DateOnly? startDate, DateOnly? dateOfBirth, DateOnly today, List<DomainError> errors)
    {
        const string field = "employment.startDate";

        if (startDate is null)
        {
            errors.Add(new DomainError(field, CustomerErrorCodes.FieldRequired));
            return;
        }

        if (startDate.Value > today)
            errors.Add(new DomainError(field, CustomerErrorCodes.DateInFuture));
        else if (dateOfBirth is not null && startDate.Value < dateOfBirth.Value)
            errors.Add(new DomainError(field, CustomerErrorCodes.DateBeforeBirth));
    }
}
