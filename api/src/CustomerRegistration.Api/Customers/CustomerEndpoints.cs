using CustomerRegistration.Api.Errors;
using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using CustomerRegistration.Api.Customers.Validation;
using CustomerRegistration.Api.Domain.Common;
using CustomerRegistration.Api.Domain.Customers;
using CustomerRegistration.Api.Domain.Customers.ValueObjects;
using Microsoft.Net.Http.Headers;

namespace CustomerRegistration.Api.Customers;

public static class CustomerEndpoints
{
    public const long MaxBodyBytes = 32 * 1024;
    private const string ProblemContentType = "application/problem+json";
    private const string ProblemTypeBase = "https://example.com/problems/";

    // Web defaults: camelCase names, case-insensitive matching, unknown properties skipped.
    // Numbers and booleans are never read from strings.
    private static readonly JsonSerializerOptions BindingOptions = new(JsonSerializerDefaults.Web)
    {
        NumberHandling = JsonNumberHandling.Strict,
    };

    // The enum converter is case-insensitive and accepts numbers, so enum fields are checked
    // against the exact names before binding.
    private static readonly (string Field, string[] Path, Type EnumType)[] EnumChecks =
    [
        ("housing.status", ["housing", "status"], typeof(HousingStatus)),
        ("employment.status", ["employment", "status"], typeof(EmploymentStatus)),
        ("governmentId.type", ["governmentId", "type"], typeof(GovernmentIdType)),
    ];

    // JSON paths by expected type. Used to pick the contract code for a binding failure.
    private static readonly HashSet<string> DateFields = new(StringComparer.Ordinal)
    {
        "dateOfBirth", "address.livingSince", "employment.startDate", "governmentId.expirationDate",
    };
    private static readonly HashSet<string> EnumFields = new(StringComparer.Ordinal)
    {
        "housing.status", "employment.status", "governmentId.type",
    };
    private static readonly HashSet<string> MoneyFields = new(StringComparer.Ordinal)
    {
        "housing.monthlyPayment", "grossAnnualIncome",
    };
    private static readonly HashSet<string> ObjectFields = new(StringComparer.Ordinal)
    {
        "name", "address", "housing", "employment", "governmentId",
    };

    public static WebApplication MapCustomerEndpoints(this WebApplication app)
    {
        app.MapPost("/api/v1/customers", CreateAsync);
        app.MapGet("/api/v1/customers/{id}", GetAsync);
        return app;
    }

    // The id is bound as text so a malformed value is answered here, before any data access,
    // and is never echoed. Only the canonical 36-character form is accepted (any letter case).
    private static async Task<IResult> GetAsync(
        string id, HttpContext context, CancellationToken cancellationToken)
    {
        if (!Guid.TryParseExact(id, "D", out var customerId))
        {
            return Problem(context, StatusCodes.Status400BadRequest, "malformed-request", "Malformed customer id");
        }

        var reader = context.RequestServices.GetRequiredService<ICustomerReader>();
        var customer = await reader.FindAsync(customerId, cancellationToken);

        return customer is null
            ? Problem(context, StatusCodes.Status404NotFound, "not-found", "Customer not found")
            : Results.Ok(customer);
    }

    private static async Task<IResult> CreateAsync(
        HttpContext context, CustomerRequestValidator validator, CancellationToken cancellationToken)
    {
        // 1. Content type and size.
        if (!IsJson(context.Request.ContentType))
        {
            return Problem(context, StatusCodes.Status415UnsupportedMediaType, "unsupported-media-type",
                "Unsupported media type");
        }

        var body = await ReadBodyAsync(context.Request, cancellationToken);
        if (body is null)
        {
            return Problem(context, StatusCodes.Status413PayloadTooLarge, "payload-too-large", "Request body too large");
        }

        // 2. JSON parsing and binding.
        CreateCustomerRequest? request;
        try
        {
            using var document = JsonDocument.Parse(body);
            if (document.RootElement.ValueKind != JsonValueKind.Object) return Malformed(context);

            foreach (var (field, path, enumType) in EnumChecks)
            {
                if (!IsValidEnumValue(document.RootElement, path, enumType))
                {
                    return ValidationProblem(context, [new DomainError(field, CustomerErrorCodes.EnumInvalid)]);
                }
            }
        }
        catch (JsonException)
        {
            return Malformed(context);
        }

        try
        {
            request = JsonSerializer.Deserialize<CreateCustomerRequest>(body, BindingOptions);
        }
        catch (JsonException ex)
        {
            return BindingFailure(context, ex);
        }

        if (request is null) return Malformed(context);

        // 3. Normalize, 4. validate.
        var normalized = CustomerRequestNormalizer.Normalize(request);
        var errors = validator.Validate(normalized);
        if (errors.Count > 0) return ValidationProblem(context, errors);

        // 5. Persist. Resolved here so a missing registration is a 500, never a validation result.
        var service = context.RequestServices.GetRequiredService<ICustomerRegistrationService>();
        var result = await service.RegisterAsync(normalized, context.Connection, cancellationToken);

        return result switch
        {
            RegistrationResult.Created created =>
                Results.Created($"/api/v1/customers/{created.Customer.Id}", created.Customer),
            RegistrationResult.Duplicate =>
                Problem(context, StatusCodes.Status409Conflict, "duplicate-customer", "Customer already registered"),
            _ => throw new InvalidOperationException("Unknown registration result."),
        };
    }

    // Absent and null are fine here (the validator reports them). Anything else must be an exact name.
    private static bool IsValidEnumValue(JsonElement root, string[] path, Type enumType)
    {
        var current = root;
        foreach (var name in path)
        {
            if (current.ValueKind != JsonValueKind.Object) return true; // wrong shape: reported by binding
            JsonElement? next = null;
            foreach (var property in current.EnumerateObject())
            {
                if (property.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) next = property.Value;
            }
            if (next is null) return true;
            current = next.Value;
        }

        return current.ValueKind switch
        {
            JsonValueKind.Null => true,
            JsonValueKind.String => Array.IndexOf(Enum.GetNames(enumType), current.GetString()) >= 0,
            _ => false,
        };
    }

    private static bool IsJson(string? contentType) =>
        MediaTypeHeaderValue.TryParse(contentType, out var parsed)
        && parsed.MediaType.Equals("application/json", StringComparison.OrdinalIgnoreCase);

    // Returns null when the body is over the limit.
    private static async Task<byte[]?> ReadBodyAsync(HttpRequest request, CancellationToken cancellationToken)
    {
        if (request.ContentLength > MaxBodyBytes) return null;

        try
        {
            using var buffer = new MemoryStream();
            var chunk = new byte[4096];
            int read;
            while ((read = await request.Body.ReadAsync(chunk, cancellationToken)) > 0)
            {
                buffer.Write(chunk, 0, read);
                if (buffer.Length > MaxBodyBytes) return null;
            }
            return buffer.ToArray();
        }
        catch (BadHttpRequestException ex) when (ex.StatusCode == StatusCodes.Status413PayloadTooLarge)
        {
            return null;
        }
    }

    private static IResult BindingFailure(HttpContext context, JsonException exception)
    {
        var field = ToFieldPath(exception.Path);
        if (field.Length == 0) return Malformed(context);

        var code = field switch
        {
            _ when DateFields.Contains(field) => CustomerErrorCodes.DateInvalid,
            _ when EnumFields.Contains(field) => CustomerErrorCodes.EnumInvalid,
            _ when MoneyFields.Contains(field) => CustomerErrorCodes.MoneyInvalid,
            "creditInquiryConsent" => CustomerErrorCodes.ConsentRequired,
            _ when ObjectFields.Contains(field) => CustomerErrorCodes.FieldRequired,
            _ => CustomerErrorCodes.StringInvalidCharacters,
        };

        return ValidationProblem(context, [new DomainError(field, code)]);
    }

    // "$.address.livingSince" becomes "address.livingSince". Only property names, never values.
    private static string ToFieldPath(string? path)
    {
        if (string.IsNullOrEmpty(path) || !path.StartsWith("$.", StringComparison.Ordinal)) return "";
        var bracket = path.IndexOf('[');
        var trimmed = bracket >= 0 ? path[..bracket] : path;
        return trimmed[2..];
    }

    private static IResult Malformed(HttpContext context) =>
        Problem(context, StatusCodes.Status400BadRequest, "malformed-request", "Malformed request body");

    private static IResult ValidationProblem(HttpContext context, IReadOnlyList<DomainError> errors) =>
        Results.Json(
            new
            {
                type = ProblemTypeBase + "validation",
                title = "Validation failed",
                status = StatusCodes.Status400BadRequest,
                errors = errors.Select(e => new { field = e.Field, code = e.Code, message = ErrorMessages.MessageFor(e.Code) }),
                traceId = TraceId(context),
            },
            contentType: ProblemContentType,
            statusCode: StatusCodes.Status400BadRequest);

    private static IResult Problem(HttpContext context, int status, string slug, string title) =>
        Results.Json(
            new { type = ProblemTypeBase + slug, title, status, traceId = TraceId(context) },
            contentType: ProblemContentType,
            statusCode: status);

    private static string TraceId(HttpContext context) =>
        Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier;
}
