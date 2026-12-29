using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using CustomerRegistration.Api.Customers;
using CustomerRegistration.Api.Tests.Support;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using RequestBuilder = CustomerRegistration.Api.Tests.Support.RequestBuilder;

namespace CustomerRegistration.Api.Tests.Integration;

// Task 9.1: HTTP-level contract behavior not covered elsewhere. No database: services are stubs.
public sealed class CustomerApiTests : IDisposable
{
    private const string Url = "/api/v1/customers";
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    private readonly CustomerPostValidationTests.StubService _service = new();
    private readonly CustomerGetTests.StubReader _reader = new();
    private readonly WebApplicationFactory<Program> _factory;

    public CustomerApiTests()
    {
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.AddSingleton<ICustomerRegistrationService>(_service);
                services.AddSingleton<ICustomerReader>(_reader);
            }));
    }

    public void Dispose() => _factory.Dispose();

    private static string ValidBody() => JsonSerializer.Serialize(RequestBuilder.Valid(), Web);

    private static StringContent Body(string text, string contentType) =>
        new(text, Encoding.UTF8) { Headers = { ContentType = System.Net.Http.Headers.MediaTypeHeaderValue.Parse(contentType) } };

    [Theory]
    [InlineData("application/json; charset=utf-8")]
    [InlineData("application/json;charset=UTF-8")]
    [InlineData("APPLICATION/JSON")]
    public async Task Post_accepts_json_content_type_variants(string contentType)
    {
        using var client = _factory.CreateClient();
        using var response = await client.PostAsync(Url, Body(ValidBody(), contentType));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Post_with_duplicate_property_names_uses_the_last_value()
    {
        // Documents actual behavior: the first (invalid) email is ignored, the last wins.
        var json = ValidBody().Replace("{", "{\"email\":\"not-an-email\",", StringComparison.Ordinal);
        using var client = _factory.CreateClient();
        using var response = await client.PostAsync(Url, Body(json, "application/json"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(1, _service.Calls);
        Assert.NotEqual("not-an-email", _service.Last!.Email);
    }

    [Theory]
    [InlineData("PUT")]
    [InlineData("DELETE")]
    [InlineData("PATCH")]
    public async Task Collection_with_unsupported_method_returns_405(string method)
    {
        using var client = _factory.CreateClient();
        using var response = await client.SendAsync(new HttpRequestMessage(new HttpMethod(method), Url));

        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
        Assert.Equal("POST", string.Join(",", response.Content.Headers.Allow));
        Assert.Equal(0, _service.Calls);
    }

    [Theory]
    [InlineData("PUT")]
    [InlineData("DELETE")]
    [InlineData("PATCH")]
    [InlineData("POST")]
    public async Task Item_with_unsupported_method_returns_405(string method)
    {
        using var client = _factory.CreateClient();
        using var response = await client.SendAsync(
            new HttpRequestMessage(new HttpMethod(method), $"{Url}/{CustomerGetTests.KnownId}"));

        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
        Assert.Equal("GET", string.Join(",", response.Content.Headers.Allow));
        Assert.Equal(0, _reader.Calls);
    }

    [Fact]
    public async Task Post_with_query_string_is_accepted()
    {
        using var client = _factory.CreateClient();
        using var response = await client.PostAsync($"{Url}?x=1", Body(ValidBody(), "application/json"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Get_with_query_string_is_accepted()
    {
        using var client = _factory.CreateClient();
        using var response = await client.GetAsync($"{Url}/{CustomerGetTests.KnownId}?x=1");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(CustomerGetTests.KnownId, _reader.LastId);
    }

    [Fact]
    public async Task Post_with_trailing_slash_is_served_like_the_plain_path()
    {
        // Documents actual behavior: ASP.NET Core routing ignores one trailing slash.
        using var client = _factory.CreateClient();
        using var response = await client.PostAsync(Url + "/", Body(ValidBody(), "application/json"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Get_with_trailing_slash_after_id_is_served_like_the_plain_path()
    {
        using var client = _factory.CreateClient();
        using var response = await client.GetAsync($"{Url}/{CustomerGetTests.KnownId}/");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("https://localhost:4200", "POST", Url)]
    [InlineData("https://localhost:5173", "POST", Url)]
    [InlineData("https://localhost:4200", "GET", Url + "/3f2c9a1e-5b7d-4c8e-9a10-1b2c3d4e5f60")]
    [InlineData("https://localhost:5173", "GET", Url + "/3f2c9a1e-5b7d-4c8e-9a10-1b2c3d4e5f60")]
    public async Task Preflight_from_allowed_origin_is_granted(string origin, string method, string path)
    {
        using var response = await Preflight(origin, method, path);

        Assert.Equal(origin, Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
        Assert.Contains(method, string.Join(",", response.Headers.GetValues("Access-Control-Allow-Methods")));
    }

    [Theory]
    [InlineData("https://evil.example.com", "POST", Url)]
    [InlineData("https://localhost:9999", "GET", Url + "/3f2c9a1e-5b7d-4c8e-9a10-1b2c3d4e5f60")]
    public async Task Preflight_from_other_origin_gets_no_cors_headers(string origin, string method, string path)
    {
        using var response = await Preflight(origin, method, path);

        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    private async Task<HttpResponseMessage> Preflight(string origin, string method, string path)
    {
        using var client = _factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Options, path);
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", method);
        request.Headers.Add("Access-Control-Request-Headers", "content-type");
        return await client.SendAsync(request);
    }
}
