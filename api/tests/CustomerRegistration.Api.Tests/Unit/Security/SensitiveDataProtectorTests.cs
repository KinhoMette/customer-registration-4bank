using System.Security.Cryptography;
using CustomerRegistration.Api.Security;
using CustomerRegistration.Api.Tests.Support;
using Microsoft.Extensions.Options;

namespace CustomerRegistration.Api.Tests.Unit.Security;

public class SensitiveDataProtectorTests
{
    private const string FakeSsn = "000-00-0000";

    private static SensitiveDataProtector Create(string? key = null) =>
        new(Options.Create(new CryptoOptions { EncryptionKey = key ?? TestKeys.NewKey(), HmacKey = TestKeys.NewKey() }));

    [Fact]
    public void RoundTrip_ReturnsOriginal()
    {
        var protector = Create();
        Assert.Equal(FakeSsn, protector.Unprotect(protector.Protect(FakeSsn)));
    }

    [Fact]
    public void RoundTrip_WorksWithLongerKey()
    {
        var protector = Create(TestKeys.NewKey(64));
        Assert.Equal("TX00000000", protector.Unprotect(protector.Protect("TX00000000")));
    }

    [Fact]
    public void Output_HasVersionNonceCiphertextAndTag()
    {
        var payload = Create().Protect(FakeSsn);
        Assert.Equal(1 + 12 + FakeSsn.Length + 16, payload.Length);
        Assert.Equal(SensitiveDataProtector.CurrentKeyVersion, payload[0]);
    }

    [Fact]
    public void SameInput_GivesDifferentCiphertext()
    {
        var protector = Create();
        Assert.NotEqual(protector.Protect(FakeSsn), protector.Protect(FakeSsn));
    }

    [Theory]
    [InlineData(0)]   // key version
    [InlineData(5)]   // nonce
    [InlineData(14)]  // ciphertext
    [InlineData(-1)]  // tag
    public void TamperedPayload_IsRejected(int index)
    {
        var protector = Create();
        var payload = protector.Protect(FakeSsn);
        payload[index < 0 ? payload.Length - 1 : index] ^= 0x01;
        Assert.ThrowsAny<CryptographicException>(() => protector.Unprotect(payload));
    }

    [Fact]
    public void TruncatedPayload_IsRejected()
    {
        Assert.ThrowsAny<CryptographicException>(() => Create().Unprotect(new byte[10]));
    }

    [Fact]
    public void DifferentKey_IsRejected()
    {
        var payload = Create().Protect(FakeSsn);
        Assert.ThrowsAny<CryptographicException>(() => Create().Unprotect(payload));
    }
}
