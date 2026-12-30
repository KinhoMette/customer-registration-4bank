
namespace CustomerRegistration.Api.Domain.Common;

/// <summary>One validation failure. <c>Field</c> is the request JSON path. It never holds a submitted value.</summary>
public sealed record DomainError(string Field, string Code);
