using CustomerRegistration.Api.Errors;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using CustomerRegistration.Api.Customers;
using CustomerRegistration.Api.Tests.Support;
using RequestBuilder = CustomerRegistration.Api.Tests.Support.RequestBuilder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace CustomerRegistration.Api.Tests.Integration;

// Task 8.1 part A. No database is used: the registration service is a stub, or absent.
public sealed class CustomerPostValidationTests : IDisposable
{
    private const string Url = "/api/v1/customers";
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    private readonly StubService _stub = new();
    private readonly WebApplicationFactory<Program> _factory;

    public CustomerPostValidationTests()
    {
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.AddSingleton<ICustomerRegistrationService>(_stub)));
    }

    public void Dispose() => _factory.Dispose();

    private static JsonObject ValidJson() =>
        JsonNode.Parse(JsonSerializer.Serialize(RequestBuilder.Valid(), Web))!.AsObject();

    private static StringContent Json(string text, string mediaType = "application/json") =>
        new(text, Encoding.UTF8, mediaType);

    private static async Task<(HttpStatusCode Status, JsonElement Body, string Raw)> Read(HttpResponseMessage r)
    {
        var raw = await r.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(raw);
        return (r.StatusCode, doc.RootElement.Clone(), raw);
    }

    private static (string Field, string Code)[] Errors(JsonElement body) =>
        body.GetProperty("errors").EnumerateArray()
            .Select(e => (e.GetProperty("field").GetString()!, e.GetProperty("code").GetString()!)).ToArray();

    private async Task<(HttpStatusCode Status, JsonElement Body, string Raw)> Post(JsonObject json)
    {
        using var client = _factory.CreateClient();
        using var response = await client.PostAsync(Url, Json(json.ToJsonString()));
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        return await Read(response);
    }

    private async Task AssertSingleBindingError(JsonObject json, string field, string code)
    {
        var (status, body, raw) = await Post(json);
        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Equal([(field, code)], Errors(body));
        Assert.Equal(0, _stub.Calls);
        Assert.False(string.IsNullOrWhiteSpace(body.GetProperty("traceId").GetString()));
        Assert.DoesNotContain("not-a-value", raw);
    }

    [Fact]
    public async Task ErrorsFromSeveralSections_AreReturnedTogether()
    {
        var json = ValidJson();
        json["email"] = "not-an-email";
        json["address"]!["zip"] = "1234";
        json["governmentId"]!["issuingAuthority"] = "ZZ";
        json["creditInquiryConsent"] = false;

        var (status, body, raw) = await Post(json);

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Equal(400, body.GetProperty("status").GetInt32());
        var errors = Errors(body);
        Assert.Contains(("email", "email.invalid"), errors);
        Assert.Contains(("address.zip", "zip.invalid_format"), errors);
        Assert.Contains(("governmentId.issuingAuthority", "id.issuing_authority_invalid"), errors);
        Assert.Contains(("creditInquiryConsent", "consent.required"), errors);
        foreach (var e in body.GetProperty("errors").EnumerateArray())
        {
            Assert.Equal(
                CustomerRegistration.Api.Errors.ErrorMessages.MessageFor(e.GetProperty("code").GetString()!),
                e.GetProperty("message").GetString());
        }
        Assert.DoesNotContain("not-an-email", raw);
        Assert.Equal(0, _stub.Calls);
    }

    [Fact]
    public async Task WrongContentType_Returns415()
    {
        using var client = _factory.CreateClient();
        using var response = await client.PostAsync(Url, Json(ValidJson().ToJsonString(), "text/plain"));
        var (status, body, _) = await Read(response);

        Assert.Equal(HttpStatusCode.UnsupportedMediaType, status);
        Assert.Equal(415, body.GetProperty("status").GetInt32());
        Assert.Equal(0, _stub.Calls);
    }

    [Fact]
    public async Task BodyOver32Kb_Returns413()
    {
        var json = ValidJson();
        json["padding"] = new string('a', 33 * 1024);

        using var client = _factory.CreateClient();
        using var response = await client.PostAsync(Url, Json(json.ToJsonString()));
        var (status, body, _) = await Read(response);

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, status);
        Assert.Equal(413, body.GetProperty("status").GetInt32());
        Assert.Equal(0, _stub.Calls);
    }

    [Fact]
    public async Task BodyOver32KbWithoutContentLength_Returns413()
    {
        var json = ValidJson();
        json["padding"] = new string('a', 33 * 1024);
        var bytes = Encoding.UTF8.GetBytes(json.ToJsonString());

        using var client = _factory.CreateClient();
        using var content = new StreamContent(new ChunkedStream(bytes));
        content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        using var request = new HttpRequestMessage(HttpMethod.Post, Url) { Content = content };
        request.Headers.TransferEncodingChunked = true;
        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
        Assert.Equal(0, _stub.Calls);
    }

    [Theory]
    [InlineData("{\"name\": ")]
    [InlineData("")]
    [InlineData("[]")]
    [InlineData("null")]
    public async Task MalformedJson_Returns400WithoutEcho(string text)
    {
        using var client = _factory.CreateClient();
        using var response = await client.PostAsync(Url, Json(text));
        var (status, body, raw) = await Read(response);

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Equal("Malformed request body", body.GetProperty("title").GetString());
        Assert.DoesNotContain("name", raw);
        Assert.Equal(0, _stub.Calls);
    }

    [Fact]
    public async Task UnknownAndServerOwnedProperties_AreIgnored()
    {
        var json = ValidJson();
        json["id"] = Guid.NewGuid().ToString();
        json["createdAtUtc"] = "2000-01-01T00:00:00Z";
        json["ipAddress"] = "1.2.3.4";
        json["extra"] = new JsonObject { ["x"] = 1 };

        using var client = _factory.CreateClient();
        using var response = await client.PostAsync(Url, Json(json.ToJsonString()));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(1, _stub.Calls);
        Assert.Equal(RequestBuilder.Valid().Ssn, _stub.Last!.Ssn);
    }

    [Fact]
    public async Task ImpossibleDate_ReturnsDateInvalid()
    {
        var json = ValidJson();
        json["dateOfBirth"] = "1988-02-30";
        await AssertSingleBindingError(json, "dateOfBirth", "date.invalid");
    }

    [Fact]
    public async Task ImpossibleNestedDate_ReturnsDateInvalidWithPath()
    {
        var json = ValidJson();
        json["address"]!["livingSince"] = "not-a-value";
        await AssertSingleBindingError(json, "address.livingSince", "date.invalid");
    }

    [Fact]
    public async Task WrongCaseEnum_ReturnsEnumInvalid()
    {
        var json = ValidJson();
        json["housing"]!["status"] = "rent";
        var (status, body, _) = await Post(json);

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Equal([("housing.status", "enum.invalid")], Errors(body));
        Assert.Equal(0, _stub.Calls);
    }

    [Fact]
    public async Task UnknownEnumValue_ReturnsEnumInvalid()
    {
        var json = ValidJson();
        json["governmentId"]!["type"] = "not-a-value";
        await AssertSingleBindingError(json, "governmentId.type", "enum.invalid");
    }

    [Fact]
    public async Task MoneyAsString_ReturnsMoneyInvalid()
    {
        var json = ValidJson();
        json["grossAnnualIncome"] = "115000";
        var (status, body, _) = await Post(json);

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Equal([("grossAnnualIncome", "money.invalid")], Errors(body));
        Assert.Equal(0, _stub.Calls);
    }

    [Fact]
    public async Task NestedMoneyAsString_ReturnsMoneyInvalidWithPath()
    {
        var json = ValidJson();
        json["housing"]!["monthlyPayment"] = "not-a-value";
        await AssertSingleBindingError(json, "housing.monthlyPayment", "money.invalid");
    }

    [Fact]
    public async Task ConsentAsString_ReturnsConsentRequired()
    {
        var json = ValidJson();
        json["creditInquiryConsent"] = "true";
        var (status, body, _) = await Post(json);

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Equal([("creditInquiryConsent", "consent.required")], Errors(body));
        Assert.Equal(0, _stub.Calls);
    }

    [Fact]
    public async Task ValidRequest_ReachesServiceAndReturns201WithLocation()
    {
        var json = ValidJson();
        json["email"] = "  Michael.Davis@Example.com ";
        json["phone"] = "(512) 555-0198";

        using var client = _factory.CreateClient();
        using var response = await client.PostAsync(Url, Json(json.ToJsonString()));
        var raw = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal($"/api/v1/customers/{StubService.CustomerId}", response.Headers.Location?.OriginalString);
        Assert.Equal("no-store", response.Headers.CacheControl?.ToString());
        Assert.Contains(StubService.CustomerId.ToString(), raw);
        Assert.Equal(1, _stub.Calls);
        // The service receives the normalized request and the connection.
        Assert.Equal("michael.davis@example.com", _stub.Last!.Email);
        Assert.Equal("+15125550198", _stub.Last.Phone);
        Assert.True(_stub.SawConnection);
    }

    [Fact]
    public async Task Duplicate_Returns409WithoutData()
    {
        _stub.Result = new RegistrationResult.Duplicate();
        using var client = _factory.CreateClient();
        using var response = await client.PostAsync(Url, Json(ValidJson().ToJsonString()));
        var (status, body, raw) = await Read(response);

        Assert.Equal(HttpStatusCode.Conflict, status);
        Assert.Equal(409, body.GetProperty("status").GetInt32());
        Assert.DoesNotContain("987-65-4321", raw);
    }

    [Fact]
    public async Task MissingService_Returns500GenericProblem()
    {
        using var plain = new WebApplicationFactory<Program>();
        using var client = plain.CreateClient();
        using var response = await client.PostAsync(Url, Json(ValidJson().ToJsonString()));
        var (status, body, raw) = await Read(response);

        Assert.Equal(HttpStatusCode.InternalServerError, status);
        Assert.Equal(500, body.GetProperty("status").GetInt32());
        Assert.DoesNotContain("ICustomerRegistrationService", raw);
    }

    internal sealed class StubService : ICustomerRegistrationService
    {
        public static readonly Guid CustomerId = Guid.Parse("11111111-2222-3333-4444-555555555555");

        public int Calls { get; private set; }
        public CreateCustomerRequest? Last { get; private set; }
        public bool SawConnection { get; private set; }
        public RegistrationResult? Result { get; set; }

        public Task<RegistrationResult> RegisterAsync(
            CreateCustomerRequest normalizedRequest, ConnectionInfo connection, CancellationToken cancellationToken)
        {
            Calls++;
            Last = normalizedRequest;
            SawConnection = connection is not null;
            return Task.FromResult(Result ?? new RegistrationResult.Created(new CustomerResponse(
                CustomerId, DateTimeOffset.UtcNow, normalizedRequest.Name!, normalizedRequest.DateOfBirth!.Value,
                "4321", normalizedRequest.Email!, normalizedRequest.Phone!, normalizedRequest.Address!,
                normalizedRequest.Housing!, normalizedRequest.Employment!, normalizedRequest.GrossAnnualIncome!.Value,
                new GovernmentIdResponse(GovernmentIdType.DRIVERS_LICENSE, "TX", new DateOnly(2029, 5, 31)))));
        }
    }

    // A stream that reports no length, so the request has no Content-Length.
    internal sealed class ChunkedStream(byte[] data) : Stream
    {
        private int _position;
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => _position; set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override int Read(byte[] buffer, int offset, int count)
        {
            var n = Math.Min(count, data.Length - _position);
            Array.Copy(data, _position, buffer, offset, n);
            _position += n;
            return n;
        }
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
