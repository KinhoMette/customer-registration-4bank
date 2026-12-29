namespace CustomerRegistration.Api.Application;

/// <summary>Returns the masked customer view, or null when the ID is unknown.</summary>
public sealed class GetCustomer(ICustomerRepository repository)
{
    public Task<CustomerView?> ExecuteAsync(Guid id, CancellationToken cancellationToken = default) =>
        repository.FindAsync(id, cancellationToken);
}
