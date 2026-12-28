using CustomerRegistration.Api.Security;
using CustomerRegistration.Api.Tests.Support;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace CustomerRegistration.Api.Tests.Unit.Security;

public class CryptoOptionsTests
{
    private static ValidateOptionsResult Validate(string? encryption, string? hmac) =>
        new CryptoOptionsValidator().Validate(null, new CryptoOptions { EncryptionKey = encryption, HmacKey = hmac });

    [Fact]
    public void TwoDifferentKeysOf32Bytes_Succeed()
    {
        Assert.True(Validate(TestKeys.NewKey(), TestKeys.NewKey()).Succeeded);
    }

    [Fact]
    public void LongerKeys_Succeed()
    {
        Assert.True(Validate(TestKeys.NewKey(64), TestKeys.NewKey(48)).Succeeded);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void MissingEncryptionKey_Fails(string? missing)
    {
        var result = Validate(missing, TestKeys.NewKey());

        Assert.True(result.Failed);
        Assert.Contains("EncryptionKey is missing", result.FailureMessage);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void MissingHmacKey_Fails(string? missing)
    {
        var result = Validate(TestKeys.NewKey(), missing);

        Assert.True(result.Failed);
        Assert.Contains("HmacKey is missing", result.FailureMessage);
    }

    [Fact]
    public void KeyShorterThan32Bytes_Fails_WithoutEchoingTheValue()
    {
        var shortKey = TestKeys.NewKey(31);

        var result = Validate(shortKey, TestKeys.NewKey());

        Assert.True(result.Failed);
        Assert.Contains("at least 32 bytes", result.FailureMessage);
        Assert.DoesNotContain(shortKey, result.FailureMessage);
    }

    [Fact]
    public void HmacKeyShorterThan32Bytes_Fails()
    {
        Assert.True(Validate(TestKeys.NewKey(), TestKeys.NewKey(16)).Failed);
    }

    [Fact]
    public void NotBase64_Fails()
    {
        var result = Validate("not base64 !!!", TestKeys.NewKey());

        Assert.True(result.Failed);
        Assert.Contains("not valid base64", result.FailureMessage);
    }

    [Fact]
    public void EqualKeys_Fail_WithoutEchoingTheValue()
    {
        var key = TestKeys.NewKey();

        var result = Validate(key, key);

        Assert.True(result.Failed);
        Assert.Contains("must be different", result.FailureMessage);
        Assert.DoesNotContain(key, result.FailureMessage);
    }

    [Fact]
    public void Host_WithMissingKey_FailsToStart()
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, config) =>
                config.AddInMemoryCollection(new Dictionary<string, string?> { ["Crypto:HmacKey"] = "" })));

        var ex = Assert.ThrowsAny<Exception>(() => factory.CreateClient());

        Assert.Contains("Crypto:HmacKey is missing", ex.ToString());
    }

    [Fact]
    public void Host_WithEqualKeys_FailsToStart()
    {
        var key = TestKeys.NewKey();
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, config) =>
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Crypto:EncryptionKey"] = key,
                    ["Crypto:HmacKey"] = key,
                })));

        var ex = Assert.ThrowsAny<Exception>(() => factory.CreateClient());

        Assert.Contains("must be different keys", ex.ToString());
    }
}
