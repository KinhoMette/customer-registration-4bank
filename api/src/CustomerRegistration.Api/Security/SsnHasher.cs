using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace CustomerRegistration.Api.Security;

/// <summary>Computes the keyed hash of a normalized SSN (###-##-####) used for duplicate detection.</summary>
public interface ISsnHasher
{
    /// <summary>Returns the 32-byte HMAC-SHA256 of the normalized SSN.</summary>
    byte[] Hash(string normalizedSsn);
}

public sealed class SsnHasher : ISsnHasher
{
    private readonly byte[] _key;

    public SsnHasher(IOptions<CryptoOptions> options)
    {
        _key = options.Value.GetHmacKeyBytes();
    }

    public byte[] Hash(string normalizedSsn)
    {
        ArgumentException.ThrowIfNullOrEmpty(normalizedSsn);
        return HMACSHA256.HashData(_key, Encoding.UTF8.GetBytes(normalizedSsn));
    }
}
