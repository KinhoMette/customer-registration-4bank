using CustomerRegistration.Api.Domain.Common;
using CustomerRegistration.Api.Domain.Customers;
using CustomerRegistration.Api.Domain.Customers.ValueObjects;

namespace CustomerRegistration.Api.Application;

/// <summary>Computes the keyed hash of a normalized SSN (###-##-####) used for duplicate detection.</summary>
public interface ISsnHasher
{
    /// <summary>Returns the 32-byte HMAC-SHA256 of the normalized SSN.</summary>
    byte[] Hash(string normalizedSsn);
}

/// <summary>Encrypts and decrypts the SSN and ID number.</summary>
public interface ISensitiveDataProtector
{
    /// <summary>Returns key version (1 byte), nonce (12), ciphertext, tag (16).</summary>
    byte[] Protect(string plaintext);

    /// <summary>Throws when the payload is malformed or was tampered with.</summary>
    string Unprotect(byte[] payload);
}

/// <summary>Values the repository stores next to the aggregate. Computed by the use case through the ports.</summary>
/// <param name="SsnHmac">Keyed hash of the normalized SSN, unique per customer.</param>
/// <param name="SsnEncrypted">Protected SSN.</param>
/// <param name="IdNumberEncrypted">Protected government ID number.</param>
public sealed record ProtectedCustomerData(byte[] SsnHmac, byte[] SsnEncrypted, byte[] IdNumberEncrypted);

public enum AddCustomerOutcome
{
    Added,

    /// <summary>A customer with the same SSN hash already exists. Nothing was stored.</summary>
    Duplicate,
}

/// <summary>
/// Storage port. <see cref="AddAsync"/> stores the customer and its consent record in one transaction and
/// reports a duplicate SSN hash, including the concurrent case, as <see cref="AddCustomerOutcome.Duplicate"/>.
/// There is no update, delete, list, or search (R2.5).
/// </summary>
public interface ICustomerRepository
{
    Task<AddCustomerOutcome> AddAsync(
        Customer customer, ProtectedCustomerData protectedData, CancellationToken cancellationToken);

    /// <summary>Returns the masked read model, or null when the customer does not exist.</summary>
    Task<CustomerView?> FindAsync(Guid id, CancellationToken cancellationToken);
}
