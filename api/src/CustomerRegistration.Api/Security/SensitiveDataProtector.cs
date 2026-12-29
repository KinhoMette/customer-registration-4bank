using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace CustomerRegistration.Api.Security;

/// <summary>Encrypts and decrypts the SSN and ID number.</summary>
public interface ISensitiveDataProtector
{
    /// <summary>Returns key version (1 byte), nonce (12), ciphertext, tag (16).</summary>
    byte[] Protect(string plaintext);

    /// <summary>Throws <see cref="CryptographicException"/> when the payload is malformed or was tampered with.</summary>
    string Unprotect(byte[] payload);
}

/// <summary>
/// AES-256-GCM. Layout: [key version][12-byte nonce][ciphertext][16-byte tag].
/// The key version byte is authenticated as associated data.
/// </summary>
public sealed class SensitiveDataProtector : ISensitiveDataProtector, Application.ISensitiveDataProtector
{
    public const byte CurrentKeyVersion = 1;
    private const int NonceSize = 12;
    private const int TagSize = 16;

    private readonly byte[] _key;

    public SensitiveDataProtector(IOptions<CryptoOptions> options)
    {
        var raw = options.Value.GetEncryptionKeyBytes();
        // AES needs 16, 24, or 32 bytes. Longer or odd-sized keys are reduced to 32 bytes with HKDF.
        _key = raw.Length == 32
            ? raw
            : HKDF.DeriveKey(HashAlgorithmName.SHA256, raw, 32, info: "sensitive-data-v1"u8.ToArray());
    }

    public byte[] Protect(string plaintext)
    {
        ArgumentNullException.ThrowIfNull(plaintext);
        var data = Encoding.UTF8.GetBytes(plaintext);
        var payload = new byte[1 + NonceSize + data.Length + TagSize];
        payload[0] = CurrentKeyVersion;

        var nonce = payload.AsSpan(1, NonceSize);
        RandomNumberGenerator.Fill(nonce);
        var cipher = payload.AsSpan(1 + NonceSize, data.Length);
        var tag = payload.AsSpan(1 + NonceSize + data.Length, TagSize);

        using var aes = new AesGcm(_key, TagSize);
        aes.Encrypt(nonce, data, cipher, tag, payload.AsSpan(0, 1));
        return payload;
    }

    public string Unprotect(byte[] payload)
    {
        ArgumentNullException.ThrowIfNull(payload);
        if (payload.Length < 1 + NonceSize + TagSize)
            throw new CryptographicException("Protected payload is too short.");
        if (payload[0] != CurrentKeyVersion)
            throw new CryptographicException("Unknown key version.");

        var cipherLength = payload.Length - 1 - NonceSize - TagSize;
        var nonce = payload.AsSpan(1, NonceSize);
        var cipher = payload.AsSpan(1 + NonceSize, cipherLength);
        var tag = payload.AsSpan(1 + NonceSize + cipherLength, TagSize);
        var data = new byte[cipherLength];

        using var aes = new AesGcm(_key, TagSize);
        aes.Decrypt(nonce, cipher, tag, data, payload.AsSpan(0, 1));
        return Encoding.UTF8.GetString(data);
    }
}
