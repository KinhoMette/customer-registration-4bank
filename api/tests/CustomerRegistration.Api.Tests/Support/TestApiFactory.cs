using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace CustomerRegistration.Api.Tests.Support;

/// <summary>
/// WebApplicationFactory that points the API at one test database and sets valid random crypto keys.
/// Usage: new TestApiFactory(testDatabase.ConnectionString). Dispose it when the test class ends.
/// </summary>
public sealed class TestApiFactory(string connectionString) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:CustomerRegistration"] = connectionString,
                ["Crypto:EncryptionKey"] = TestKeys.NewKey(),
                ["Crypto:HmacKey"] = TestKeys.NewKey(),
            });
        });
    }
}
