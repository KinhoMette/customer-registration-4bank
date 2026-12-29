namespace CustomerRegistration.Api.Customers.Validation;

/// <summary>One validation failure. <c>Field</c> is the request JSON path. It never holds a submitted value.</summary>
public sealed record FieldError(string Field, string Code);
