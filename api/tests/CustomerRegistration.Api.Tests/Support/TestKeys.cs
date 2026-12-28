using System.Runtime.CompilerServices;
using System.Security.Cryptography;

namespace CustomerRegistration.Api.Tests.Support;

/// <summary>
/// Random in-memory keys for tests. Nothing is stored in the repository.
/// The module initializer sets environment variables so every test host starts with valid keys.
/// </summary>
public static class TestKeys
{
    public static string NewKey(int bytes = 32) => Convert.ToBase64String(RandomNumberGenerator.GetBytes(bytes));

    [ModuleInitializer]
    internal static void SetEnvironmentKeys()
    {
        Environment.SetEnvironmentVariable("Crypto__EncryptionKey", NewKey());
        Environment.SetEnvironmentVariable("Crypto__HmacKey", NewKey());
    }
}
