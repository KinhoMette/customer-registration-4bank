namespace CustomerRegistration.Api.Domain;

/// <summary>Date of birth (R3, Q7, D1). The age is measured on <c>today</c>, the UTC date of the clock.</summary>
public sealed record DateOfBirth
{
    public const string Field = "dateOfBirth";
    public const int MinAge = 18;
    public const int MaxAge = 120;

    private DateOfBirth(DateOnly value) => Value = value;

    public DateOnly Value { get; }

    public static DomainResult<DateOfBirth> Create(DateOnly? dateOfBirth, DateOnly today)
    {
        var errors = new List<FieldError>();

        if (dateOfBirth is null)
        {
            errors.Add(new FieldError(Field, ErrorCodes.FieldRequired));
        }
        else if (dateOfBirth.Value > today)
        {
            errors.Add(new FieldError(Field, ErrorCodes.DateInFuture));
        }
        else
        {
            var age = AgeInWholeYears(dateOfBirth.Value, today);
            if (age < MinAge) errors.Add(new FieldError(Field, ErrorCodes.DobTooYoung));
            else if (age > MaxAge) errors.Add(new FieldError(Field, ErrorCodes.DobTooOld));
        }

        return DomainResult<DateOfBirth>.From(errors, () => new DateOfBirth(dateOfBirth!.Value));
    }

    /// <summary>
    /// Whole years on <paramref name="today"/>. A 02/29 birthday falls on 02/28 in non-leap years
    /// (DateOnly.AddYears behavior, D1). Callers pass a date on or after <paramref name="dateOfBirth"/>.
    /// </summary>
    public static int AgeInWholeYears(DateOnly dateOfBirth, DateOnly today)
    {
        var age = today.Year - dateOfBirth.Year;
        if (dateOfBirth.AddYears(age) > today) age--;
        return age;
    }
}
