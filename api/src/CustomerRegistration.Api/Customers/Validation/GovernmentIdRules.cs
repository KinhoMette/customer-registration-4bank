using CustomerRegistration.Api.Errors;

namespace CustomerRegistration.Api.Customers.Validation;

/// <summary>
/// Government ID rules (R8, Q14, D4, D12). Expects a normalized request (strings trimmed, ID number
/// uppercased without whitespace). Null and empty both count as missing. The expiration is compared with
/// the server UTC date: before it is expired, the date itself is accepted, and more than 20 years after it
/// is too far. Errors never hold the submitted value.
/// </summary>
public static class GovernmentIdRules
{
    public const int NumberMinLength = 4;
    public const int NumberMaxLength = 30;
    public const int MaxExpirationYears = 20;

    /// <summary>ISO 3166-1 alpha-2 officially assigned codes (D12). Case-sensitive, uppercase only.</summary>
    public static readonly IReadOnlySet<string> CountryCodes = new HashSet<string>(StringComparer.Ordinal)
    {
        "AD", "AE", "AF", "AG", "AI", "AL", "AM", "AO", "AQ", "AR", "AS", "AT", "AU", "AW", "AX", "AZ",
        "BA", "BB", "BD", "BE", "BF", "BG", "BH", "BI", "BJ", "BL", "BM", "BN", "BO", "BQ", "BR", "BS",
        "BT", "BV", "BW", "BY", "BZ", "CA", "CC", "CD", "CF", "CG", "CH", "CI", "CK", "CL", "CM", "CN",
        "CO", "CR", "CU", "CV", "CW", "CX", "CY", "CZ", "DE", "DJ", "DK", "DM", "DO", "DZ", "EC", "EE",
        "EG", "EH", "ER", "ES", "ET", "FI", "FJ", "FK", "FM", "FO", "FR", "GA", "GB", "GD", "GE", "GF",
        "GG", "GH", "GI", "GL", "GM", "GN", "GP", "GQ", "GR", "GS", "GT", "GU", "GW", "GY", "HK", "HM",
        "HN", "HR", "HT", "HU", "ID", "IE", "IL", "IM", "IN", "IO", "IQ", "IR", "IS", "IT", "JE", "JM",
        "JO", "JP", "KE", "KG", "KH", "KI", "KM", "KN", "KP", "KR", "KW", "KY", "KZ", "LA", "LB", "LC",
        "LI", "LK", "LR", "LS", "LT", "LU", "LV", "LY", "MA", "MC", "MD", "ME", "MF", "MG", "MH", "MK",
        "ML", "MM", "MN", "MO", "MP", "MQ", "MR", "MS", "MT", "MU", "MV", "MW", "MX", "MY", "MZ", "NA",
        "NC", "NE", "NF", "NG", "NI", "NL", "NO", "NP", "NR", "NU", "NZ", "OM", "PA", "PE", "PF", "PG",
        "PH", "PK", "PL", "PM", "PN", "PR", "PS", "PT", "PW", "PY", "QA", "RE", "RO", "RS", "RU", "RW",
        "SA", "SB", "SC", "SD", "SE", "SG", "SH", "SI", "SJ", "SK", "SL", "SM", "SN", "SO", "SR", "SS",
        "ST", "SV", "SX", "SY", "SZ", "TC", "TD", "TF", "TG", "TH", "TJ", "TK", "TL", "TM", "TN", "TO",
        "TR", "TT", "TV", "TW", "TZ", "UA", "UG", "UM", "US", "UY", "UZ", "VA", "VC", "VE", "VG", "VI",
        "VN", "VU", "WF", "WS", "YE", "YT", "ZA", "ZM", "ZW",
    };

    public static void Validate(CreateCustomerRequest request, DateOnly today, List<FieldError> errors)
    {
        var id = request.GovernmentId;

        var typeUsable = ValidateType(id?.Type, errors);
        ValidateNumber(id?.Number, errors);
        ValidateAuthority(typeUsable ? id!.Type : null, id?.IssuingAuthority, errors);
        ValidateExpiration(id?.ExpirationDate, today, errors);
    }

    private static bool ValidateType(GovernmentIdType? type, List<FieldError> errors)
    {
        const string field = "governmentId.type";

        if (type is null)
        {
            errors.Add(new FieldError(field, ErrorCodes.FieldRequired));
            return false;
        }

        if (!Enum.IsDefined(type.Value))
        {
            errors.Add(new FieldError(field, ErrorCodes.EnumInvalid));
            return false;
        }

        return true;
    }

    // 4 to 30 ASCII letters or digits. No per-type format check (Q14).
    private static void ValidateNumber(string? number, List<FieldError> errors)
    {
        const string field = "governmentId.number";

        if (string.IsNullOrEmpty(number))
        {
            errors.Add(new FieldError(field, ErrorCodes.FieldRequired));
            return;
        }

        if (number.Length is < NumberMinLength or > NumberMaxLength || !number.All(char.IsAsciiLetterOrDigit))
            errors.Add(new FieldError(field, ErrorCodes.IdNumberInvalid));
    }

    // When the type is missing or invalid, the authority can only be checked for presence.
    private static void ValidateAuthority(GovernmentIdType? type, string? authority, List<FieldError> errors)
    {
        const string field = "governmentId.issuingAuthority";

        if (string.IsNullOrEmpty(authority))
        {
            errors.Add(new FieldError(field, ErrorCodes.FieldRequired));
            return;
        }

        if (type is null) return;

        var valid = type.Value switch
        {
            GovernmentIdType.DRIVERS_LICENSE or GovernmentIdType.STATE_ID =>
                AddressRules.StateCodes.Contains(authority),
            GovernmentIdType.FOREIGN_PASSPORT =>
                authority != "US" && CountryCodes.Contains(authority),
            _ => authority == "US",
        };

        if (!valid) errors.Add(new FieldError(field, ErrorCodes.IdIssuingAuthorityInvalid));
    }

    private static void ValidateExpiration(DateOnly? expiration, DateOnly today, List<FieldError> errors)
    {
        const string field = "governmentId.expirationDate";

        if (expiration is null)
        {
            errors.Add(new FieldError(field, ErrorCodes.FieldRequired));
            return;
        }

        if (expiration.Value < today)
            errors.Add(new FieldError(field, ErrorCodes.IdExpired));
        else if (expiration.Value > today.AddYears(MaxExpirationYears))
            errors.Add(new FieldError(field, ErrorCodes.IdExpirationTooFar));
    }
}
