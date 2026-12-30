using CustomerRegistration.Api.Domain.Common;
using CustomerRegistration.Api.Domain.Customers;

namespace CustomerRegistration.Api.Domain.Customers.ValueObjects;

/// <summary>
/// US phone number in E.164 form (R4, D10). Create expects a normalized value: +1XXXXXXXXXX when the
/// input had 10 digits, or 11 digits starting with 1. Null and empty both count as missing.
/// </summary>
public sealed record PhoneNumber
{
    public const string Field = "phone";

    private PhoneNumber(string value) => Value = value;

    public override string ToString() => Value;

    public string Value { get; }

    public static DomainResult<PhoneNumber> Create(string? phone)
    {
        var errors = new List<DomainError>();

        if (string.IsNullOrEmpty(phone)) errors.Add(new DomainError(Field, CustomerErrorCodes.FieldRequired));
        else if (!IsValidE164UsPhone(phone)) errors.Add(new DomainError(Field, CustomerErrorCodes.PhoneInvalid));

        return DomainResult<PhoneNumber>.From(errors, () => new PhoneNumber(phone!));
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
