using CustomerRegistration.Api.Domain.Common;
using CustomerRegistration.Api.Domain.Customers;

namespace CustomerRegistration.Api.Domain.Customers.ValueObjects;

/// <summary>US ZIP code: ##### or #####-#### with ASCII digits only.</summary>
public sealed record ZipCode
{
    private ZipCode(string value) => Value = value;

    public string Value { get; }

    /// <param name="field">Request JSON path used in the errors.</param>
    public static DomainResult<ZipCode> Create(string field, string? zip)
    {
        var errors = new List<DomainError>();
        if (string.IsNullOrEmpty(zip)) errors.Add(new DomainError(field, CustomerErrorCodes.FieldRequired));
        else if (!HasZipShape(zip)) errors.Add(new DomainError(field, CustomerErrorCodes.ZipInvalidFormat));
        return DomainResult<ZipCode>.From(errors, () => new ZipCode(zip!));
    }

    public override string ToString() => Value;

    private static bool HasZipShape(string zip)
    {
        if (zip.Length is not (5 or 10)) return false;
        for (var i = 0; i < zip.Length; i++)
        {
            var c = zip[i];
            if (i == 5 ? c != '-' : c is < '0' or > '9') return false;
        }
        return true;
    }
}
