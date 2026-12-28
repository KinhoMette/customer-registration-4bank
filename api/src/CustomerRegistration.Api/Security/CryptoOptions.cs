using System.Security.Cryptography;
using Microsoft.Extensions.Options;

namespace CustomerRegistration.Api.Security;

/// <summary>
/// Keys for encrypting the SSN and ID number and for the SSN HMAC.
/// Values are base64 and come only from user-secrets or environment variables
/// (<c>Crypto__EncryptionKey</c>, <c>Crypto__HmacKey</c>). Never put them in appsettings files.
/// </summary>
public sealed class CryptoOptions
{
    public const string SectionName = "Crypto";
    public const int MinKeyBytes = 32;

    public string? EncryptionKey { get; set; }
    public string? HmacKey { get; set; }

    /// <summary>Decoded encryption key. Call only after validation succeeded.</summary>
    public byte[] GetEncryptionKeyBytes() => Convert.FromBase64String(EncryptionKey!);

    /// <summary>Decoded HMAC key. Call only after validation succeeded.</summary>
    public byte[] GetHmacKeyBytes() => Convert.FromBase64String(HmacKey!);
}

/// <summary>Fails startup when a key is missing, invalid, shorter than 32 bytes, or equal to the other key.</summary>
public sealed class CryptoOptionsValidator : IValidateOptions<CryptoOptions>
{
    public ValidateOptionsResult Validate(string? name, CryptoOptions options)
    {
        // Messages name the setting only. They never include a key value.
        var failures = new List<string>();
        var encryption = Decode(nameof(CryptoOptions.EncryptionKey), options.EncryptionKey, failures);
        var hmac = Decode(nameof(CryptoOptions.HmacKey), options.HmacKey, failures);

        if (encryption is not null && hmac is not null
            && CryptographicOperations.FixedTimeEquals(encryption, hmac))
        {
            failures.Add("Crypto:EncryptionKey and Crypto:HmacKey must be different keys.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }

    private static byte[]? Decode(string setting, string? value, List<string> failures)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            failures.Add($"Crypto:{setting} is missing. Set it with user-secrets or an environment variable.");
            return null;
        }

        Span<byte> buffer = new byte[value.Length];
        if (!Convert.TryFromBase64String(value, buffer, out var written))
        {
            failures.Add($"Crypto:{setting} is not valid base64.");
            return null;
        }

        if (written < CryptoOptions.MinKeyBytes)
        {
            failures.Add($"Crypto:{setting} must be at least {CryptoOptions.MinKeyBytes} bytes.");
            return null;
        }

        return buffer[..written].ToArray();
    }
}

public static class CryptoOptionsExtensions
{
    /// <summary>Binds the Crypto section and validates it when the host starts.</summary>
    public static IServiceCollection AddCryptoOptions(this IServiceCollection services)
    {
        services.AddSingleton<IValidateOptions<CryptoOptions>, CryptoOptionsValidator>();
        services.AddOptions<CryptoOptions>()
            .BindConfiguration(CryptoOptions.SectionName)
            .ValidateOnStart();
        return services;
    }
}
