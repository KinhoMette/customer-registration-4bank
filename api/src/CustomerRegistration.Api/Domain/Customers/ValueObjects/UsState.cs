using CustomerRegistration.Api.Domain.Common;
using CustomerRegistration.Api.Domain.Customers;

namespace CustomerRegistration.Api.Domain.Customers.ValueObjects;

/// <summary>US state code (Q12): the 50 states and DC. Territories and military codes are out of scope.</summary>
public sealed record UsState
{
    /// <summary>Case-sensitive, uppercase only.</summary>
    public static readonly IReadOnlySet<string> Codes = new HashSet<string>(StringComparer.Ordinal)
    {
        "AL", "AK", "AZ", "AR", "CA", "CO", "CT", "DE", "DC", "FL", "GA", "HI", "ID", "IL", "IN", "IA", "KS",
        "KY", "LA", "ME", "MD", "MA", "MI", "MN", "MS", "MO", "MT", "NE", "NV", "NH", "NJ", "NM", "NY", "NC",
        "ND", "OH", "OK", "OR", "PA", "RI", "SC", "SD", "TN", "TX", "UT", "VT", "VA", "WA", "WV", "WI", "WY",
    };

    private UsState(string code) => Code = code;

    public string Code { get; }

    public static bool IsValid(string? code) => code is not null && Codes.Contains(code);

    /// <param name="field">Request JSON path used in the errors.</param>
    public static DomainResult<UsState> Create(string field, string? code)
    {
        var errors = new List<DomainError>();
        if (string.IsNullOrEmpty(code)) errors.Add(new DomainError(field, CustomerErrorCodes.FieldRequired));
        else if (!Codes.Contains(code)) errors.Add(new DomainError(field, CustomerErrorCodes.StateInvalid));
        return DomainResult<UsState>.From(errors, () => new UsState(code!));
    }

    public override string ToString() => Code;
}
