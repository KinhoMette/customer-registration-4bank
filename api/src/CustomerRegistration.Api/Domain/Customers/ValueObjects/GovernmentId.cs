using CustomerRegistration.Api.Domain.Common;
using CustomerRegistration.Api.Domain.Customers;

namespace CustomerRegistration.Api.Domain.Customers.ValueObjects;

/// <summary>
/// Government ID (R8, Q14, D4, D12). Create expects normalized input (strings trimmed, ID number
/// uppercased without whitespace). The plain ID number stays in memory only: the application layer encrypts it
/// (task 17.3). ToString never prints it. Null and empty both count as missing. The expiration is compared with
/// the server UTC date: before it is expired, the date itself is accepted, and more than 20 years after it
/// is too far. Errors never hold the submitted value.
/// </summary>
public sealed record GovernmentId
{
    public const string TypeField = "governmentId.type";

    public const int NumberMinLength = 4;
    public const int NumberMaxLength = 30;
    public const int MaxExpirationYears = 20;

    private GovernmentId(GovernmentIdType type, string number, string issuingAuthority, DateOnly expirationDate)
    {
        Type = type;
        Number = number;
        IssuingAuthority = issuingAuthority;
        ExpirationDate = expirationDate;
    }

    public GovernmentIdType Type { get; }
    public string Number { get; }
    public string IssuingAuthority { get; }
    public DateOnly ExpirationDate { get; }

    public string NumberLast4 => Number.Length <= 4 ? Number : Number[^4..];

    public static DomainResult<GovernmentId> Create(
        GovernmentIdType? type, string? number, string? issuingAuthority, DateOnly? expirationDate, DateOnly today)
    {
        var errors = new List<DomainError>();

        var typeUsable = ValidateType(type, errors);
        ValidateNumber(number, errors);
        ValidateAuthority(typeUsable ? type : null, issuingAuthority, errors);
        ValidateExpiration(expirationDate, today, errors);

        return DomainResult<GovernmentId>.From(
            errors, () => new GovernmentId(type!.Value, number!, issuingAuthority!, expirationDate!.Value));
    }

    public override string ToString() => $"GovernmentId({Type}, number redacted)";

    private static bool ValidateType(GovernmentIdType? type, List<DomainError> errors)
    {
        const string field = TypeField;

        if (type is null)
        {
            errors.Add(new DomainError(field, CustomerErrorCodes.FieldRequired));
            return false;
        }

        if (!Enum.IsDefined(type.Value))
        {
            errors.Add(new DomainError(field, CustomerErrorCodes.EnumInvalid));
            return false;
        }

        return true;
    }

    // 4 to 30 ASCII letters or digits. No per-type format check (Q14).
    private static void ValidateNumber(string? number, List<DomainError> errors)
    {
        const string field = "governmentId.number";

        if (string.IsNullOrEmpty(number))
        {
            errors.Add(new DomainError(field, CustomerErrorCodes.FieldRequired));
            return;
        }

        if (number.Length is < NumberMinLength or > NumberMaxLength || !number.All(char.IsAsciiLetterOrDigit))
            errors.Add(new DomainError(field, CustomerErrorCodes.IdNumberInvalid));
    }

    // When the type is missing or invalid, the authority can only be checked for presence.
    private static void ValidateAuthority(GovernmentIdType? type, string? authority, List<DomainError> errors)
    {
        const string field = "governmentId.issuingAuthority";

        if (string.IsNullOrEmpty(authority))
        {
            errors.Add(new DomainError(field, CustomerErrorCodes.FieldRequired));
            return;
        }

        if (type is null) return;

        var valid = type.Value switch
        {
            GovernmentIdType.DRIVERS_LICENSE or GovernmentIdType.STATE_ID =>
                UsState.IsValid(authority),
            GovernmentIdType.FOREIGN_PASSPORT =>
                authority != "US" && CountryCode.IsValid(authority),
            _ => authority == "US",
        };

        if (!valid) errors.Add(new DomainError(field, CustomerErrorCodes.IdIssuingAuthorityInvalid));
    }

    private static void ValidateExpiration(DateOnly? expiration, DateOnly today, List<DomainError> errors)
    {
        const string field = "governmentId.expirationDate";

        if (expiration is null)
        {
            errors.Add(new DomainError(field, CustomerErrorCodes.FieldRequired));
            return;
        }

        if (expiration.Value < today)
            errors.Add(new DomainError(field, CustomerErrorCodes.IdExpired));
        else if (expiration.Value > today.AddYears(MaxExpirationYears))
            errors.Add(new DomainError(field, CustomerErrorCodes.IdExpirationTooFar));
    }
}
