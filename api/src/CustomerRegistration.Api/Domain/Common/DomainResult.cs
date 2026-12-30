
namespace CustomerRegistration.Api.Domain.Common;

/// <summary>
/// Outcome of a domain factory: a valid value or the list of field errors. Never both.
/// Factories collect every error of their own part, so callers can report all errors together.
/// </summary>
public sealed class DomainResult<T>
{
    private readonly T? _value;

    private DomainResult(T? value, IReadOnlyList<DomainError> errors)
    {
        _value = value;
        Errors = errors;
    }

    public bool IsSuccess => Errors.Count == 0;

    public IReadOnlyList<DomainError> Errors { get; }

    /// <summary>The valid value. Throws when the result holds errors.</summary>
    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException("The result holds errors and has no value.");

    public static DomainResult<T> Success(T value) => new(value, []);

    public static DomainResult<T> Failure(IReadOnlyList<DomainError> errors) =>
        errors.Count == 0
            ? throw new ArgumentException("A failure needs at least one error.", nameof(errors))
            : new(default, errors);

    /// <summary>Success when <paramref name="errors"/> is empty, otherwise a failure.</summary>
    internal static DomainResult<T> From(List<DomainError> errors, Func<T> create) =>
        errors.Count == 0 ? Success(create()) : Failure(errors);
}
