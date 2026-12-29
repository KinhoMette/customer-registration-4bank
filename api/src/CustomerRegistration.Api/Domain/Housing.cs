namespace CustomerRegistration.Api.Domain;

/// <summary>
/// Housing status and monthly payment (R6, Q9, D6). RENT and OWN_MORTGAGE require a payment. OTHER accepts
/// one. OWN_FREE_AND_CLEAR and LIVING_WITH_FAMILY reject any payment, including 0 (only null means "not
/// provided").
/// </summary>
public sealed record Housing
{
    public const decimal PaymentMin = 0.01m;
    public const decimal PaymentMax = 100_000.00m;

    private Housing(HousingStatus status, Money? monthlyPayment)
    {
        Status = status;
        MonthlyPayment = monthlyPayment;
    }

    public HousingStatus Status { get; }
    public Money? MonthlyPayment { get; }

    public static DomainResult<Housing> Create(HousingStatus? status, decimal? monthlyPayment)
    {
        const string statusField = "housing.status";
        const string paymentField = "housing.monthlyPayment";

        if (status is null)
            return Fail(statusField, ErrorCodes.FieldRequired);

        if (!Enum.IsDefined(status.Value))
            return Fail(statusField, ErrorCodes.EnumInvalid);

        switch (status.Value)
        {
            case HousingStatus.RENT:
            case HousingStatus.OWN_MORTGAGE:
                return WithPayment(status.Value, Money.Create(paymentField, monthlyPayment, PaymentMin, PaymentMax));
            case HousingStatus.OTHER when monthlyPayment is not null:
                return WithPayment(status.Value, Money.Create(paymentField, monthlyPayment, PaymentMin, PaymentMax));
            case HousingStatus.OTHER:
                return DomainResult<Housing>.Success(new Housing(status.Value, null));
            default:
                // Any value, including 0, is rejected. Only null means "not provided".
                return monthlyPayment is not null
                    ? Fail(paymentField, ErrorCodes.FieldNotAllowed)
                    : DomainResult<Housing>.Success(new Housing(status.Value, null));
        }
    }

    private static DomainResult<Housing> WithPayment(HousingStatus status, DomainResult<Money> payment) =>
        payment.IsSuccess
            ? DomainResult<Housing>.Success(new Housing(status, payment.Value))
            : DomainResult<Housing>.Failure(payment.Errors);

    private static DomainResult<Housing> Fail(string field, string code) =>
        DomainResult<Housing>.Failure([new FieldError(field, code)]);
}
