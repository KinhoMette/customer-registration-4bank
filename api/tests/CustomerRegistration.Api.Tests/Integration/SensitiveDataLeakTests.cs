using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using CustomerRegistration.Api.Customers;
using CustomerRegistration.Api.Data;
using CustomerRegistration.Api.Tests.Support;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RequestBuilder = CustomerRegistration.Api.Tests.Support.RequestBuilder;

namespace CustomerRegistration.Api.Tests.Integration;

// Task 9.2 (R2.4, R11.1, R11.4, R11.5; review items S01, S02, S03).
// Sentinel values are fictitious and unique. None of them may appear in a response body or header
// (except where the read endpoint returns a field by design, see BodyMayContain) or in any captured log.
// The stub-based tests use no database. The database tests are skipped without CUSTOMER_REGISTRATION_TEST_DB.
internal static class Sentinels
{
    // Fictitious: area 987 is in the range that is never assigned to a person.
    public const string Ssn = "987-65-4329";
    public const string IdNumber = "SNTL4207731X";
    public const string DobIso = "1971-03-17";
    public const string Income = "187654.32";
    public const string Phone = "+15125550177";
    public const string Email = "sentinel.leak@example.com";
    public const string FamilyName = "Sentinelfamily";

    public static readonly DateOnly Dob = new(1971, 3, 17);
    public const decimal IncomeValue = 187654.32m;

    // Secrets that no response and no log may ever hold.
    public static string[] Secrets(string ssn = Ssn) =>
        [ssn, ssn.Replace("-", ""), IdNumber];

    // Everything that must stay out of logs and out of error responses.
    public static string[] All(string ssn = Ssn) =>
    [
        ..Secrets(ssn), DobIso, "03/17/1971", "19710317", Income, "187654", Phone, "5125550177", Email, FamilyName,
    ];

    public static CreateCustomerRequest Request(string ssn = Ssn) =>
        RequestBuilder.Valid()
            .WithSsn(ssn)
            .WithIdNumber(IdNumber)
            .WithDateOfBirth(Dob)
            .WithGrossAnnualIncome(IncomeValue)
            .WithPhone(Phone)
            .WithEmail(Email)
            .WithFamilyName(FamilyName)
            .WithIdExpiration(DateOnly.FromDateTime(DateTime.UtcNow).AddYears(3));

    public static CustomerResponse Response(Guid id) => new(
        id, DateTimeOffset.UtcNow, new PersonName("Michael", "Robert", FamilyName, null), Dob,
        Ssn[^4..], Email, Phone,
        new AddressRequest("412 W 4th St", "Apt 12", "Austin", "TX", "78701", new DateOnly(2022, 1, 1)),
        new HousingRequest(HousingStatus.RENT, 1850m),
        new EmploymentRequest(EmploymentStatus.EMPLOYED_FULL_TIME, "Example Corp", "Analyst", new DateOnly(2021, 1, 1)),
        IncomeValue,
        new GovernmentIdResponse(GovernmentIdType.DRIVERS_LICENSE, "TX", new DateOnly(2029, 5, 31)));
}

internal sealed record Seen(HttpStatusCode Status, string Body, string Headers, HttpResponseMessage Response);

internal static class Leaks
{
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    public static string Json(object value) => JsonSerializer.Serialize(value, Web);

    public static StringContent Content(string text, string mediaType = "application/json") =>
        new(text, Encoding.UTF8, mediaType);

    public static async Task<Seen> Read(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        var headers = new StringBuilder();
        foreach (var h in response.Headers.Concat(response.Content.Headers))
        {
            headers.Append(h.Key).Append(": ").Append(string.Join(", ", h.Value)).Append('\n');
        }
        return new Seen(response.StatusCode, body, headers.ToString(), response);
    }

    public static IReadOnlyList<string> Find(string haystack, IEnumerable<string> tokens) =>
        tokens.Where(t => haystack.Contains(t, StringComparison.OrdinalIgnoreCase)).ToList();

    // Body, headers, and logs must hold none of the tokens. Header names Server and X-Powered-By must be absent.
    public static void AssertClean(Seen seen, LogCapture logs, IEnumerable<string> bodyTokens, IEnumerable<string>? logTokens = null)
    {
        Assert.Empty(Find(seen.Body, bodyTokens));
        Assert.Empty(Find(seen.Headers, Sentinels.All().Concat(bodyTokens)));
        Assert.False(seen.Response.Headers.Contains("Server"));
        Assert.False(seen.Response.Headers.Contains("X-Powered-By"));
        Assert.Empty(logs.FindLeaks(logTokens ?? bodyTokens));
    }
}

public sealed class SensitiveDataLeakTests : IDisposable
{
    private const string Url = "/api/v1/customers";
    private static readonly Guid KnownId = Guid.Parse("3f2c9a1e-5b7d-4c8e-9a10-1b2c3d4e5f60");

    private readonly LogCapture _logs = new();
    private readonly StubService _service = new();
    private readonly StubReader _reader = new();
    private readonly WebApplicationFactory<Program> _factory;

    public SensitiveDataLeakTests()
    {
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseLogCapture(_logs);
            builder.ConfigureTestServices(services =>
            {
                services.AddSingleton<ICustomerRegistrationService>(_service);
                services.AddSingleton<ICustomerReader>(_reader);
            });
        });
    }

    public void Dispose() => _factory.Dispose();

    private async Task<Seen> Post(string json, string mediaType = "application/json")
    {
        using var client = _factory.CreateClient();
        using var response = await client.PostAsync(Url, Leaks.Content(json, mediaType));
        return await Leaks.Read(response);
    }

    private static JsonObject ValidJson() => JsonNode.Parse(Leaks.Json(Sentinels.Request()))!.AsObject();

    // --- Sanity: the capture sees the framework logs, and it detects a planted value. ---

    [Fact]
    public async Task LogCapture_sees_framework_logs_and_finds_planted_values()
    {
        var seen = await Post(ValidJson().ToJsonString());

        Assert.Equal(HttpStatusCode.Created, seen.Status);
        Assert.Contains(_logs.Entries, e => e.Category.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal));

        var factory = _factory.Services.GetRequiredService<ILoggerFactory>();
        factory.CreateLogger("Canary").LogInformation("planted {Value}", "canary-123-45-6789");
        Assert.Single(_logs.FindLeaks(["canary-123-45-6789"]));
    }

    // --- 201 ---

    [Fact]
    public async Task Created_201_has_no_ssn_or_id_number_and_location_holds_only_the_id()
    {
        var seen = await Post(ValidJson().ToJsonString());

        Assert.Equal(HttpStatusCode.Created, seen.Status);
        var location = seen.Response.Headers.Location!.OriginalString;
        Assert.Matches(new Regex("^/api/v1/customers/[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$"), location);
        Assert.Empty(Leaks.Find(location, Sentinels.All()));

        // The created customer response follows the read model: no full SSN, no ID number, last4 only.
        using var doc = JsonDocument.Parse(seen.Body);
        Assert.Equal("4329", doc.RootElement.GetProperty("ssnLast4").GetString());
        Assert.False(doc.RootElement.GetProperty("governmentId").TryGetProperty("number", out _));

        // The response body may hold fields the client already sent and the contract returns. Secrets never.
        Leaks.AssertClean(seen, _logs, Sentinels.Secrets(), Sentinels.All());
    }

    // --- 400: validation failures. Each invalid value must not be echoed. ---

    private static readonly Dictionary<string, (Action<JsonObject> Mutate, string Token)> Invalid = new()
    {
        ["ssn-bad-shape"] = (j => j["ssn"] = "987-65-4329-X", "4329-X"),
        ["ssn-invalid-number"] = (j => j["ssn"] = "666-65-4329", "666-65-4329"),
        ["id-number-chars"] = (j => j["governmentId"]!["number"] = "SNTL-4207-731X", "SNTL-4207-731X"),
        ["dob-too-young"] = (j => j["dateOfBirth"] = "2020-03-17", "2020-03-17"),
        ["phone-bad"] = (j => j["phone"] = "+1 512 555 0177 ext 9", "555 0177"),
        ["email-bad"] = (j => j["email"] = "sentinel.leak@example", "sentinel.leak@example"),
        ["income-negative"] = (j => j["grossAnnualIncome"] = -187654.32m, "-187654.32"),
        ["name-chars"] = (j => j["name"]!["givenName"] = "Sentinel123", "Sentinel123"),
        ["consent-false"] = (j => j["creditInquiryConsent"] = false, "consent-false-unused"),
        // Binding failures.
        ["dob-impossible-date"] = (j => j["dateOfBirth"] = "1971-02-30", "1971-02-30"),
        ["income-as-string"] = (j => j["grossAnnualIncome"] = "187654.32x", "187654.32x"),
        ["enum-unknown"] = (j => j["housing"]!["status"] = "SNTLENUM", "SNTLENUM"),
        ["consent-as-string"] = (j => j["creditInquiryConsent"] = "SNTLCONSENT", "SNTLCONSENT"),
        ["object-as-string"] = (j => j["address"] = "SNTLADDRESS", "SNTLADDRESS"),
    };

    [Theory]
    [MemberData(nameof(InvalidKeys))]
    public async Task Rejected_400_never_echoes_values_in_body_headers_or_logs(string key)
    {
        var (mutate, token) = Invalid[key];
        var json = ValidJson();
        mutate(json);

        var seen = await Post(json.ToJsonString());

        Assert.Equal(HttpStatusCode.BadRequest, seen.Status);
        Assert.Equal("application/problem+json", seen.Response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(0, _service.Calls);
        var tokens = Sentinels.All().Append(token).ToArray();
        Leaks.AssertClean(seen, _logs, tokens);
    }

    public static IEnumerable<object[]> InvalidKeys() => Invalid.Keys.Select(k => new object[] { k });

    [Fact]
    public async Task Several_validation_errors_at_once_leak_nothing()
    {
        var json = ValidJson();
        json["email"] = "sentinel.leak@example";
        json["ssn"] = "666-65-4329";
        json["governmentId"]!["number"] = "SNTL-4207-731X";
        json["dateOfBirth"] = "2020-03-17";

        var seen = await Post(json.ToJsonString());

        Assert.Equal(HttpStatusCode.BadRequest, seen.Status);
        Leaks.AssertClean(seen, _logs, Sentinels.All().Concat(["666-65-4329", "SNTL-4207-731X", "2020-03-17", "sentinel.leak@example"]));
    }

    // --- 415, 413, malformed JSON ---

    [Fact]
    public async Task Unsupported_media_type_415_leaks_nothing()
    {
        var seen = await Post(ValidJson().ToJsonString(), "text/plain");

        Assert.Equal(HttpStatusCode.UnsupportedMediaType, seen.Status);
        Leaks.AssertClean(seen, _logs, Sentinels.All());
    }

    [Fact]
    public async Task Body_too_large_413_leaks_nothing()
    {
        var json = ValidJson();
        json["padding"] = new string('a', 33 * 1024);

        var seen = await Post(json.ToJsonString());

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, seen.Status);
        Leaks.AssertClean(seen, _logs, Sentinels.All());
    }

    [Theory]
    [InlineData("{\"ssn\":\"987-65-4329\",\"email\":\"sentinel.leak@exam")] // truncated
    [InlineData("{\"ssn\":\"987-65-4329\" \"governmentId\":{\"number\":\"SNTL4207731X\"}}")] // missing comma
    [InlineData("[\"987-65-4329\",\"SNTL4207731X\"]")] // wrong root
    public async Task Malformed_json_400_leaks_nothing(string text)
    {
        var seen = await Post(text);

        Assert.Equal(HttpStatusCode.BadRequest, seen.Status);
        Leaks.AssertClean(seen, _logs, Sentinels.All());
    }

    // --- 409 (stub) ---

    [Fact]
    public async Task Duplicate_409_leaks_nothing()
    {
        _service.Result = new RegistrationResult.Duplicate();

        var seen = await Post(ValidJson().ToJsonString());

        Assert.Equal(HttpStatusCode.Conflict, seen.Status);
        Leaks.AssertClean(seen, _logs, Sentinels.All());
    }

    // --- 500 ---

    [Fact]
    public async Task Throwing_service_500_leaks_nothing_in_response_or_logs()
    {
        _service.Throw = true;

        var seen = await Post(ValidJson().ToJsonString());

        Assert.Equal(HttpStatusCode.InternalServerError, seen.Status);
        Assert.Equal("application/problem+json", seen.Response.Content.Headers.ContentType?.MediaType);
        Assert.DoesNotContain("StubFailure", seen.Body);
        Assert.DoesNotContain("   at ", seen.Body);
        Leaks.AssertClean(seen, _logs, Sentinels.All());
    }

    [Fact]
    public async Task Throwing_reader_500_leaks_nothing_in_response_or_logs()
    {
        _reader.Throw = true;
        using var client = _factory.CreateClient();
        using var response = await client.GetAsync($"{Url}/{KnownId}");
        var seen = await Leaks.Read(response);

        Assert.Equal(HttpStatusCode.InternalServerError, seen.Status);
        Leaks.AssertClean(seen, _logs, Sentinels.All());
    }

    // --- GET ---

    [Fact]
    public async Task Get_200_returns_no_ssn_or_id_number_and_logs_nothing()
    {
        using var client = _factory.CreateClient();
        using var response = await client.GetAsync($"{Url}/{KnownId}");
        var seen = await Leaks.Read(response);

        Assert.Equal(HttpStatusCode.OK, seen.Status);
        // The read endpoint returns date of birth, email, phone, and income by design (contract).
        // The full SSN and the ID number must never be returned. Headers and logs hold none of the values.
        Leaks.AssertClean(seen, _logs, Sentinels.Secrets(), Sentinels.All());
        Assert.Contains("4329", seen.Body); // last4 only
    }

    [Fact]
    public async Task Get_404_and_400_leak_nothing()
    {
        using var client = _factory.CreateClient();
        using var notFound = await client.GetAsync($"{Url}/0f2c9a1e-5b7d-4c8e-9a10-1b2c3d4e5f61");
        var seenNotFound = await Leaks.Read(notFound);
        Assert.Equal(HttpStatusCode.NotFound, seenNotFound.Status);
        Leaks.AssertClean(seenNotFound, _logs, Sentinels.All());

        using var malformed = await client.GetAsync($"{Url}/SNTL4207731X");
        var seenMalformed = await Leaks.Read(malformed);
        Assert.Equal(HttpStatusCode.BadRequest, seenMalformed.Status);
        // A value placed in the URL path by the client is written by ASP.NET Core's own request logging
        // ("Request starting ... GET /api/v1/customers/{path}"). The app cannot prevent that, so only the
        // response is checked here. Secrets belong in the POST body, never in a URL.
        Assert.Empty(Leaks.Find(seenMalformed.Body, Sentinels.All()));
        Assert.Empty(Leaks.Find(seenMalformed.Headers, Sentinels.All()));
        Assert.Empty(_logs.FindLeaks(Sentinels.All().Where(s => s != Sentinels.IdNumber)));
    }

    // --- Header hardening ---

    [Fact]
    public void Kestrel_is_configured_without_the_server_header()
    {
        var options = _factory.Services.GetRequiredService<IOptions<KestrelServerOptions>>().Value;

        Assert.False(options.AddServerHeader);
    }

    [Fact]
    public async Task No_response_exposes_server_or_powered_by_headers()
    {
        using var client = _factory.CreateClient();
        var responses = new List<HttpResponseMessage>
        {
            await client.GetAsync($"{Url}/{KnownId}"),
            await client.GetAsync($"{Url}/{Guid.Empty}"),
            await client.GetAsync($"{Url}/bad"),
            await client.PostAsync(Url, Leaks.Content(ValidJson().ToJsonString())),
            await client.PostAsync(Url, Leaks.Content("{", "application/json")),
            await client.PostAsync(Url, Leaks.Content("x", "text/plain")),
            await client.GetAsync("/does-not-exist"),
        };

        foreach (var r in responses)
        {
            Assert.False(r.Headers.Contains("Server"), $"Server header on {(int)r.StatusCode}");
            Assert.False(r.Headers.Contains("X-Powered-By"), $"X-Powered-By header on {(int)r.StatusCode}");
            r.Dispose();
        }
    }

    private sealed class StubService : ICustomerRegistrationService
    {
        public int Calls { get; private set; }
        public bool Throw { get; set; }
        public RegistrationResult? Result { get; set; }

        public Task<RegistrationResult> RegisterAsync(
            CreateCustomerRequest normalizedRequest, ConnectionInfo connection, CancellationToken cancellationToken)
        {
            Calls++;
            if (Throw) throw new InvalidOperationException("StubFailure");
            return Task.FromResult(Result ?? new RegistrationResult.Created(Sentinels.Response(KnownId)));
        }
    }

    private sealed class StubReader : ICustomerReader
    {
        public bool Throw { get; set; }

        public Task<CustomerResponse?> FindAsync(Guid id, CancellationToken cancellationToken)
        {
            if (Throw) throw new InvalidOperationException("StubFailure");
            return Task.FromResult<CustomerResponse?>(id == KnownId ? Sentinels.Response(KnownId) : null);
        }
    }
}

// Needs PostgreSQL: every test is SKIPPED unless CUSTOMER_REGISTRATION_TEST_DB is set.
// The constructor must not touch the database, because skipped tests are still constructed.
public sealed class SensitiveDataLeakDatabaseTests(TestDatabase database) : IClassFixture<TestDatabase>, IDisposable
{
    private const string Url = "/api/v1/customers";
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    private readonly LogCapture _logs = new();
    private TestApiFactory? _root;
    private WebApplicationFactory<Program>? _factory;

    public void Dispose()
    {
        _factory?.Dispose();
        _root?.Dispose();
    }

    private WebApplicationFactory<Program> Host
    {
        get
        {
            if (_factory is null)
            {
                _root = new TestApiFactory(database.ConnectionString);
                _factory = _root.WithWebHostBuilder(b => b.UseLogCapture(_logs));
            }
            return _factory;
        }
    }

    [DatabaseFact]
    public async Task Stored_rows_have_no_plaintext_ssn_or_id_number()
    {
        const string ssn = "987-65-4331";
        using var client = Host.CreateClient();
        using var response = await client.PostAsJsonAsync(Url, Sentinels.Request(ssn), Web);
        var seen = await Leaks.Read(response);
        Assert.Equal(HttpStatusCode.Created, seen.Status);

        List<string> rows;
        await using (var scope = Host.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CustomerDbContext>();
            var customers = await db.Database.SqlQueryRaw<string>("SELECT c::text AS \"Value\" FROM customers c").ToListAsync();
            var consents = await db.Database.SqlQueryRaw<string>("SELECT c::text AS \"Value\" FROM consent_records c").ToListAsync();
            rows = customers.Concat(consents).ToList();
        }

        Assert.NotEmpty(rows);
        var secrets = Sentinels.Secrets(ssn);
        Assert.All(rows, row => Assert.Empty(Leaks.Find(row, secrets)));
        Leaks.AssertClean(seen, _logs, secrets, Sentinels.All(ssn));
    }

    [DatabaseFact]
    public async Task Duplicate_409_path_leaks_nothing_in_response_or_logs()
    {
        const string ssn = "987-65-4332";
        using var client = Host.CreateClient();
        using var first = await client.PostAsJsonAsync(Url, Sentinels.Request(ssn), Web);
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        using var second = await client.PostAsJsonAsync(Url, Sentinels.Request(ssn), Web);
        var seen = await Leaks.Read(second);

        Assert.Equal(HttpStatusCode.Conflict, seen.Status);
        Leaks.AssertClean(seen, _logs, Sentinels.All(ssn));
    }
}
