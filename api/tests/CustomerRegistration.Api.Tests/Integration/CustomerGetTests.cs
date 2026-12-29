using System.Net;
using System.Text.Json;
using CustomerRegistration.Api.Customers;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace CustomerRegistration.Api.Tests.Integration;

// Task 8.2. No database is used: the reader is a stub.
public sealed class CustomerGetTests : IDisposable
{
    internal static readonly Guid KnownId = Guid.Parse("3f2c9a1e-5b7d-4c8e-9a10-1b2c3d4e5f60");

    private readonly StubReader _reader = new();
    private readonly WebApplicationFactory<Program> _factory;

    public CustomerGetTests()
    {
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.AddSingleton<ICustomerReader>(_reader)));
    }

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task Found_returns_200_with_masked_shape_and_no_store()
    {
        using var client = _factory.CreateClient();
        using var response = await client.GetAsync($"/api/v1/customers/{KnownId}");
        var raw = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("no-store", response.Headers.CacheControl?.ToString());
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());

        using var doc = JsonDocument.Parse(raw);
        var root = doc.RootElement;
        Assert.Equal(KnownId, root.GetProperty("id").GetGuid());
        Assert.Equal("4321", root.GetProperty("ssnLast4").GetString());
        Assert.Equal("RENT", root.GetProperty("housing").GetProperty("status").GetString());
        Assert.Equal("DRIVERS_LICENSE", root.GetProperty("governmentId").GetProperty("type").GetString());
        Assert.Equal("1988-05-22", root.GetProperty("dateOfBirth").GetString());

        var names = root.EnumerateObject().Select(p => p.Name).ToHashSet();
        foreach (var forbidden in new[] { "ssn", "ssnHmac", "ssnEncrypted", "creditInquiryConsent", "consent", "consentRecords" })
        {
            Assert.DoesNotContain(forbidden, names);
        }
        Assert.False(root.GetProperty("governmentId").TryGetProperty("number", out _));
        Assert.Equal(KnownId, _reader.LastId);
    }

    [Theory]
    [InlineData("3F2C9A1E-5B7D-4C8E-9A10-1B2C3D4E5F60")] // upper case
    [InlineData("3f2c9a1e-5b7d-4c8e-9a10-1b2c3d4e5f60")] // lower case
    public async Task Id_letter_case_is_accepted(string id)
    {
        using var client = _factory.CreateClient();
        using var response = await client.GetAsync($"/api/v1/customers/{id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(KnownId, _reader.LastId);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("not-a-guid-at-all-not-a-guid-at-all-")]
    [InlineData("3f2c9a1e-5b7d-4c8e-9a10-1b2c3d4e5f6")]   // too short
    [InlineData("3f2c9a1e-5b7d-4c8e-9a10-1b2c3d4e5f600")] // too long
    [InlineData("{3f2c9a1e-5b7d-4c8e-9a10-1b2c3d4e5f60}")] // braces
    [InlineData("3f2c9a1e5b7d4c8e9a101b2c3d4e5f60")]       // no hyphens
    [InlineData("3f2c9a1e--4c8e-9a10-1b2c3d4e5f60")]       // empty segment
    [InlineData("zzzzzzzz-5b7d-4c8e-9a10-1b2c3d4e5f60")]   // letters outside hex
    public async Task Malformed_id_returns_400_without_echo_or_data_access(string id)
    {
        using var client = _factory.CreateClient();
        using var response = await client.GetAsync($"/api/v1/customers/{Uri.EscapeDataString(id)}");
        var raw = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("no-store", response.Headers.CacheControl?.ToString());
        Assert.DoesNotContain(id, raw);
        Assert.Equal(0, _reader.Calls);

        using var doc = JsonDocument.Parse(raw);
        Assert.Equal(400, doc.RootElement.GetProperty("status").GetInt32());
        Assert.True(doc.RootElement.TryGetProperty("traceId", out _));
    }

    [Fact]
    public async Task Empty_id_segment_is_not_a_customer_route()
    {
        using var client = _factory.CreateClient();
        using var response = await client.GetAsync("/api/v1/customers/");

        Assert.NotEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(0, _reader.Calls);
    }

    [Theory]
    [InlineData("0f2c9a1e-5b7d-4c8e-9a10-1b2c3d4e5f61")] // unknown
    [InlineData("00000000-0000-0000-0000-000000000000")] // all zero
    public async Task Unknown_id_returns_404_with_problem_body(string id)
    {
        using var client = _factory.CreateClient();
        using var response = await client.GetAsync($"/api/v1/customers/{id}");
        var raw = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("no-store", response.Headers.CacheControl?.ToString());
        Assert.DoesNotContain(id, raw);

        using var doc = JsonDocument.Parse(raw);
        Assert.Equal(404, doc.RootElement.GetProperty("status").GetInt32());
        Assert.True(doc.RootElement.TryGetProperty("traceId", out _));
    }

    private static CustomerResponse Sample() => new(
        KnownId,
        new DateTimeOffset(2025, 6, 15, 0, 0, 0, TimeSpan.Zero),
        new PersonName("Michael", "Robert", "Davis", null),
        new DateOnly(1988, 5, 22),
        "4321",
        "michael.davis@example.com",
        "+15125550198",
        new AddressRequest("412 W 4th St", "Apt 12", "Austin", "TX", "78701", new DateOnly(2022, 1, 1)),
        new HousingRequest(HousingStatus.RENT, 1850m),
        new EmploymentRequest(EmploymentStatus.EMPLOYED_FULL_TIME, "Example Corp", "Analyst", new DateOnly(2021, 1, 1)),
        115000m,
        new GovernmentIdResponse(GovernmentIdType.DRIVERS_LICENSE, "TX", new DateOnly(2029, 5, 31)));

    internal sealed class StubReader : ICustomerReader
    {
        public int Calls { get; private set; }
        public Guid? LastId { get; private set; }

        public Task<CustomerResponse?> FindAsync(Guid id, CancellationToken cancellationToken)
        {
            Calls++;
            LastId = id;
            return Task.FromResult<CustomerResponse?>(id == KnownId ? Sample() : null);
        }
    }
}
