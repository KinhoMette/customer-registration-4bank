using CustomerRegistration.Api.Security;
using CustomerRegistration.Api.Tests.Support;
using Microsoft.Extensions.Options;

namespace CustomerRegistration.Api.Tests.Unit.Security;

public class SsnHasherTests
{
    private const string Ssn = "123-45-6789"; // fictitious

    private static SsnHasher Create(string hmacKey) =>
        new(Options.Create(new CryptoOptions { EncryptionKey = TestKeys.NewKey(), HmacKey = hmacKey }));

    [Fact]
    public void SameSsnAndKey_GiveSame32ByteValue()
    {
        var hasher = Create(TestKeys.NewKey());

        var first = hasher.Hash(Ssn);
        var second = hasher.Hash(Ssn);

        Assert.Equal(32, first.Length);
        Assert.Equal(first, second);
    }

    [Fact]
    public void SameKeyInTwoInstances_GiveSameValue()
    {
        var key = TestKeys.NewKey();
        Assert.Equal(Create(key).Hash(Ssn), Create(key).Hash(Ssn));
    }

    [Fact]
    public void DifferentKeys_GiveDifferentValues()
    {
        Assert.NotEqual(Create(TestKeys.NewKey()).Hash(Ssn), Create(TestKeys.NewKey()).Hash(Ssn));
    }

    [Fact]
    public void DifferentSsns_GiveDifferentValues()
    {
        var hasher = Create(TestKeys.NewKey());
        Assert.NotEqual(hasher.Hash(Ssn), hasher.Hash("123-45-6780"));
    }

    [Fact]
    public void EmptySsn_IsRejected()
    {
        Assert.Throws<ArgumentException>(() => Create(TestKeys.NewKey()).Hash(""));
    }
}
