namespace CustomerRegistration.Api.Customers;

/// <summary>Read side of the customer API. Returns the masked response, or null when the id is unknown.</summary>
public interface ICustomerReader
{
    Task<CustomerResponse?> FindAsync(Guid id, CancellationToken cancellationToken);
}
