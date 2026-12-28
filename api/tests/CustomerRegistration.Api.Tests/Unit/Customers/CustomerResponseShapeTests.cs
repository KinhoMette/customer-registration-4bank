using CustomerRegistration.Api.Customers;

namespace CustomerRegistration.Api.Tests.Unit.Customers;

public class CustomerResponseShapeTests
{
    private static IEnumerable<string> AllPropertyNames(Type type, HashSet<Type>? seen = null)
    {
        seen ??= new HashSet<Type>();
        if (!seen.Add(type)) yield break;
        foreach (var p in type.GetProperties())
        {
            yield return p.Name;
            var t = Nullable.GetUnderlyingType(p.PropertyType) ?? p.PropertyType;
            if (t.Namespace == type.Namespace && t.IsClass)
                foreach (var n in AllPropertyNames(t, seen)) yield return n;
        }
    }

    [Fact]
    public void CustomerResponse_exposes_no_full_ssn_id_number_hash_or_ciphertext()
    {
        var forbidden = new[] { "Ssn", "IdNumber", "Number", "Hmac", "Hash", "Encrypted", "Cipher", "Consent" };
        var offending = AllPropertyNames(typeof(CustomerResponse))
            .Where(n => n != "SsnLast4" && forbidden.Any(f => n.Contains(f, StringComparison.OrdinalIgnoreCase)))
            .ToList();

        Assert.Empty(offending);
        Assert.Contains("SsnLast4", AllPropertyNames(typeof(CustomerResponse)));
    }

    [Fact]
    public void CreateCustomerRequest_has_no_server_owned_fields()
    {
        var names = AllPropertyNames(typeof(CreateCustomerRequest)).ToList();
        foreach (var banned in new[] { "Id", "CreatedAtUtc", "IpAddress", "ConsentVersion", "ConsentTimestamp" })
            Assert.DoesNotContain(banned, names);
    }
}
