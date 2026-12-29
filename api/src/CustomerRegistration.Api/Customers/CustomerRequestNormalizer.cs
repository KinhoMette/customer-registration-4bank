using System.Text;

namespace CustomerRegistration.Api.Customers;

// Produces one normalized form of the request before validation. It never rejects input:
// values that cannot be normalized (for example a phone with the wrong digit count) are kept
// trimmed so the validator reports them.
public static class CustomerRequestNormalizer
{
    public static CreateCustomerRequest Normalize(CreateCustomerRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        return request with
        {
            Name = request.Name is null ? null : new PersonName(
                NormalizeName(request.Name.GivenName),
                NormalizeName(request.Name.MiddleName),
                NormalizeName(request.Name.FamilyName),
                NormalizeName(request.Name.Suffix)),
            Ssn = Trim(request.Ssn),
            Email = Trim(request.Email)?.ToLowerInvariant(),
            Phone = NormalizePhone(request.Phone),
            Address = request.Address is null ? null : request.Address with
            {
                Street = Trim(request.Address.Street),
                Unit = Trim(request.Address.Unit),
                City = Trim(request.Address.City),
                State = Trim(request.Address.State),
                Zip = Trim(request.Address.Zip),
            },
            Employment = request.Employment is null ? null : request.Employment with
            {
                EmployerName = Trim(request.Employment.EmployerName),
                JobTitle = Trim(request.Employment.JobTitle),
            },
            GovernmentId = request.GovernmentId is null ? null : request.GovernmentId with
            {
                Number = NormalizeIdNumber(request.GovernmentId.Number),
                IssuingAuthority = Trim(request.GovernmentId.IssuingAuthority),
            },
        };
    }

    private static string? Trim(string? value) => value?.Trim();

    private static string? NormalizeName(string? value)
    {
        var trimmed = Trim(value);
        if (trimmed is null) return null;
        return trimmed.Replace('\u2019', '\'').Normalize(NormalizationForm.FormC);
    }

    // 10 digits, or 11 digits starting with 1, become +1XXXXXXXXXX. Anything else stays trimmed.
    private static string? NormalizePhone(string? value)
    {
        var trimmed = Trim(value);
        if (trimmed is null) return null;

        if (!HasCommonPhoneShape(trimmed)) return trimmed;

        var digits = new StringBuilder();
        foreach (var c in trimmed)
        {
            if (c is >= '0' and <= '9') digits.Append(c);
        }

        return digits.Length switch
        {
            10 => "+1" + digits,
            11 when digits[0] == '1' => "+" + digits,
            _ => trimmed,
        };
    }

    // Common shape: only digits, spaces, hyphens, dots, parentheses (balanced, never closed
    // before opened) and an optional leading "+".
    private static bool HasCommonPhoneShape(string value)
    {
        var depth = 0;
        for (var i = 0; i < value.Length; i++)
        {
            var c = value[i];
            switch (c)
            {
                case >= '0' and <= '9':
                case ' ':
                case '-':
                case '.':
                    break;
                case '+' when i == 0:
                    break;
                case '(':
                    depth++;
                    break;
                case ')':
                    if (--depth < 0) return false;
                    break;
                default:
                    return false;
            }
        }
        return depth == 0;
    }

    private static string? NormalizeIdNumber(string? value)
    {
        var trimmed = Trim(value);
        if (trimmed is null) return null;

        var sb = new StringBuilder(trimmed.Length);
        foreach (var c in trimmed)
        {
            if (!char.IsWhiteSpace(c)) sb.Append(char.ToUpperInvariant(c));
        }
        return sb.ToString();
    }
}
