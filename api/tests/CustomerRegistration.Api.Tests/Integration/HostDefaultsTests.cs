using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CustomerRegistration.Api.Tests.Integration;

public class HostDefaultsTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task UnknownRoute_ReturnsSecurityHeaders()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/no-such-route");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("no-store", response.Headers.CacheControl?.ToString());
        Assert.Equal("nosniff", Assert.Single(response.Headers.GetValues("X-Content-Type-Options")));
        Assert.Equal("no-referrer", Assert.Single(response.Headers.GetValues("Referrer-Policy")));
    }

    [Fact]
    public async Task Preflight_FromNonListedOrigin_HasNoCorsHeaders()
    {
        using var client = factory.CreateClient();
        using var request = PreflightFrom("https://evil.example.com");

        var response = await client.SendAsync(request);

        Assert.DoesNotContain(response.Headers, h => h.Key.StartsWith("Access-Control-", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Preflight_FromConfiguredOrigin_AllowsThatOrigin()
    {
        using var client = factory.CreateClient();
        using var request = PreflightFrom("https://localhost:4200");

        var response = await client.SendAsync(request);

        Assert.Equal("https://localhost:4200", Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
    }

    private static HttpRequestMessage PreflightFrom(string origin)
    {
        var request = new HttpRequestMessage(HttpMethod.Options, "/customers");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "content-type");
        return request;
    }
}
