using CustomerRegistration.Api.Domain.Common;
using CustomerRegistration.Api.Domain.Customers;

namespace CustomerRegistration.Api.Domain.Customers.ValueObjects;

/// <summary>
/// Email address (R4, Q13, D10). Create expects a trimmed and lowercased value. Null and empty both
/// count as missing. Errors never hold the submitted value.
/// </summary>
public sealed record Email
{
    public const string Field = "email";
    public const int MaxLength = 254;
    public const int LocalPartMaxLength = 64;
    public const int DomainLabelMaxLength = 63;

    private Email(string value) => Value = value;

    public override string ToString() => Value;

    public string Value { get; }

    public static DomainResult<Email> Create(string? email)
    {
        var errors = new List<DomainError>();

        if (string.IsNullOrEmpty(email)) errors.Add(new DomainError(Field, CustomerErrorCodes.FieldRequired));
        else if (!IsValidEmail(email)) errors.Add(new DomainError(Field, CustomerErrorCodes.EmailInvalid));

        return DomainResult<Email>.From(errors, () => new Email(email!));
    }

    // Exactly one '@'. ASCII only (internationalized addresses are rejected, pending owner decision).
    // Local part: 1 to 64 characters from the unquoted dot-atom set, no leading, trailing, or doubled dot.
    // Domain: at least two dot-separated labels of letters, digits, and inner hyphens, each up to 63 characters.
    private static bool IsValidEmail(string email)
    {
        if (email.Length > MaxLength) return false;

        var at = email.IndexOf('@');
        if (at < 0 || at != email.LastIndexOf('@')) return false;

        return IsValidLocalPart(email.AsSpan(0, at)) && IsValidDomain(email.AsSpan(at + 1));
    }

    private static bool IsValidLocalPart(ReadOnlySpan<char> local)
    {
        if (local.Length is 0 or > LocalPartMaxLength) return false;
        if (local[0] == '.' || local[^1] == '.') return false;

        var previousWasDot = false;
        foreach (var c in local)
        {
            var isDot = c == '.';
            if (isDot && previousWasDot) return false;
            if (!isDot && !IsLocalPartCharacter(c)) return false;
            previousWasDot = isDot;
        }
        return true;
    }

    private static bool IsLocalPartCharacter(char c) =>
        c is (>= 'a' and <= 'z') or (>= 'A' and <= 'Z') or (>= '0' and <= '9')
            or '!' or '#' or '$' or '%' or '&' or '\'' or '*' or '+' or '-' or '/'
            or '=' or '?' or '^' or '_' or '`' or '{' or '|' or '}' or '~';

    private static bool IsValidDomain(ReadOnlySpan<char> domain)
    {
        if (domain.IsEmpty || domain.IndexOf('.') < 0) return false;

        var labelCount = 0;
        foreach (var range in domain.Split('.'))
        {
            if (!IsValidDomainLabel(domain[range])) return false;
            labelCount++;
        }
        return labelCount >= 2;
    }

    private static bool IsValidDomainLabel(ReadOnlySpan<char> label)
    {
        if (label.Length is 0 or > DomainLabelMaxLength) return false;
        if (label[0] == '-' || label[^1] == '-') return false;

        foreach (var c in label)
        {
            var ok = c is (>= 'a' and <= 'z') or (>= 'A' and <= 'Z') or (>= '0' and <= '9') or '-';
            if (!ok) return false;
        }
        return true;
    }
}
