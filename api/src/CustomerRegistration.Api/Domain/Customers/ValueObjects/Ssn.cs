using CustomerRegistration.Api.Domain.Common;
using CustomerRegistration.Api.Domain.Customers;

namespace CustomerRegistration.Api.Domain.Customers.ValueObjects;

/// <summary>
/// Social Security number in the form ###-##-#### (R3.8, Q8). Create expects a trimmed value.
/// The aggregate holds the plain value in memory only. The application layer (task 17.3) hashes and
/// encrypts it through its ports, so Domain has no dependency on the Security namespace.
/// ToString never prints the number.
/// </summary>
public sealed record Ssn
{
    public const string Field = "ssn";

    private Ssn(string value) => Value = value;

    public string Value { get; }

    public string Last4 => Value[^4..];

    public static DomainResult<Ssn> Create(string? ssn)
    {
        var errors = new List<DomainError>();

        if (string.IsNullOrEmpty(ssn))
        {
            errors.Add(new DomainError(Field, CustomerErrorCodes.FieldRequired));
        }
        else if (!HasSsnShape(ssn))
        {
            errors.Add(new DomainError(Field, CustomerErrorCodes.SsnInvalidFormat));
        }
        else
        {
            var areaIsInvalid = ssn.StartsWith("000", StringComparison.Ordinal)
                || ssn.StartsWith("666", StringComparison.Ordinal);
            var groupIsInvalid = ssn.AsSpan(4, 2) is "00";
            var serialIsInvalid = ssn.AsSpan(7, 4) is "0000";
            if (areaIsInvalid || groupIsInvalid || serialIsInvalid)
            {
                errors.Add(new DomainError(Field, CustomerErrorCodes.SsnInvalidNumber));
            }
        }

        return DomainResult<Ssn>.From(errors, () => new Ssn(ssn!));
    }

    public override string ToString() => "Ssn(redacted)";

    // Exactly ###-##-#### with ASCII digits only. No trailing characters of any kind.
    private static bool HasSsnShape(string ssn)
    {
        if (ssn.Length != 11) return false;
        for (var i = 0; i < ssn.Length; i++)
        {
            var c = ssn[i];
            var isHyphenPosition = i is 3 or 6;
            if (isHyphenPosition ? c != '-' : c is < '0' or > '9') return false;
        }
        return true;
    }
}
