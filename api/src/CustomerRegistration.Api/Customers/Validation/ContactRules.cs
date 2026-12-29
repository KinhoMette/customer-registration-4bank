using CustomerRegistration.Api.Errors;

namespace CustomerRegistration.Api.Customers.Validation;

/// <summary>
/// Email and phone rules (R4, Q13, D10). Expects a normalized request: email trimmed and lowercased,
/// phone converted to +1XXXXXXXXXX when it had 10 digits, or 11 digits starting with 1. Null and empty
/// both count as missing. Errors never hold the submitted value.
/// </summary>
public static class ContactRules
{
    public const int EmailMaxLength = 254;
    public const int EmailLocalPartMaxLength = 64;
    public const int EmailDomainLabelMaxLength = 63;

    public static void Validate(CreateCustomerRequest request, List<FieldError> errors)
    {
        ValidateEmail(request.Email, errors);
        ValidatePhone(request.Phone, errors);
    }

    private static void ValidateEmail(string? email, List<FieldError> errors)
    {
        const string field = "email";

        if (string.IsNullOrEmpty(email))
        {
            errors.Add(new FieldError(field, ErrorCodes.FieldRequired));
            return;
        }

        if (!IsValidEmail(email)) errors.Add(new FieldError(field, ErrorCodes.EmailInvalid));
    }

    // Exactly one '@'. ASCII only (internationalized addresses are rejected, pending owner decision).
    // Local part: 1 to 64 characters from the unquoted dot-atom set, no leading, trailing, or doubled dot.
    // Domain: at least two dot-separated labels of letters, digits, and inner hyphens, each up to 63 characters.
    private static bool IsValidEmail(string email)
    {
        if (email.Length > EmailMaxLength) return false;

        var at = email.IndexOf('@');
        if (at < 0 || at != email.LastIndexOf('@')) return false;

        return IsValidLocalPart(email.AsSpan(0, at)) && IsValidDomain(email.AsSpan(at + 1));
    }

    private static bool IsValidLocalPart(ReadOnlySpan<char> local)
    {
        if (local.Length is 0 or > EmailLocalPartMaxLength) return false;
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
        if (label.Length is 0 or > EmailDomainLabelMaxLength) return false;
        if (label[0] == '-' || label[^1] == '-') return false;

        foreach (var c in label)
        {
            var ok = c is (>= 'a' and <= 'z') or (>= 'A' and <= 'Z') or (>= '0' and <= '9') or '-';
            if (!ok) return false;
        }
        return true;
    }

    private static void ValidatePhone(string? phone, List<FieldError> errors)
    {
        const string field = "phone";

        if (string.IsNullOrEmpty(phone))
        {
            errors.Add(new FieldError(field, ErrorCodes.FieldRequired));
            return;
        }

        if (!IsValidE164UsPhone(phone)) errors.Add(new FieldError(field, ErrorCodes.PhoneInvalid));
    }

    // After normalization a usable phone is exactly +1 then 10 ASCII digits, where the area code
    // and the exchange start with 2 to 9. Anything the normalizer left untouched fails here.
    private static bool IsValidE164UsPhone(string phone)
    {
        if (phone.Length != 12 || phone[0] != '+' || phone[1] != '1') return false;

        for (var i = 2; i < phone.Length; i++)
        {
            if (phone[i] is < '0' or > '9') return false;
        }

        return phone[2] >= '2' && phone[5] >= '2';
    }
}
