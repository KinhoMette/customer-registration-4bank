using CustomerRegistration.Api.Domain.Common;
using CustomerRegistration.Api.Domain.Customers;

namespace CustomerRegistration.Api.Domain.Customers.ValueObjects;

/// <summary>
/// An amount in USD with at most two decimals (Q10, Q11). More than two decimals is <c>money.invalid</c>.
/// A value outside the range, including a negative one, is <c>money.out_of_range</c>. Null is missing.
/// Callers with an optional amount check for null before calling Create.
/// </summary>
public sealed record Money
{
    public const decimal IncomeMin = 0m;
    public const decimal IncomeMax = 10_000_000.00m;

    /// <summary>The only currency supported (Q10).</summary>
    public const string Currency = "USD";

    private Money(decimal amount) => Amount = amount;

    public override string ToString() =>
        $"{Amount.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)} {Currency}";

    public decimal Amount { get; }

    public static DomainResult<Money> Create(string field, decimal? value, decimal min, decimal max)
    {
        var errors = new List<DomainError>();

        if (value is null)
        {
            errors.Add(new DomainError(field, CustomerErrorCodes.FieldRequired));
        }
        else if (decimal.Round(value.Value, 2) != value.Value)
        {
            errors.Add(new DomainError(field, CustomerErrorCodes.MoneyInvalid));
        }
        else if (value.Value < min || value.Value > max)
        {
            errors.Add(new DomainError(field, CustomerErrorCodes.MoneyOutOfRange));
        }

        return DomainResult<Money>.From(errors, () => new Money(value!.Value));
    }

    public static DomainResult<Money> CreateGrossAnnualIncome(decimal? value) =>
        Create("grossAnnualIncome", value, IncomeMin, IncomeMax);
}
