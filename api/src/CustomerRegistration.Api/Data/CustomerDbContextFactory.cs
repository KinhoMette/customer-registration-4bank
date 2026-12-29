using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CustomerRegistration.Api.Data;

// Used only by `dotnet ef` at design time. It never opens a connection.
// The connection string may come from CUSTOMER_REGISTRATION_DESIGN_CONNECTION; the default is a fake host without credentials.
public class CustomerDbContextFactory : IDesignTimeDbContextFactory<CustomerDbContext>
{
    public const string EnvironmentVariable = "CUSTOMER_REGISTRATION_DESIGN_CONNECTION";
    private const string FakeConnection = "Host=design-time.invalid;Database=customer_registration";

    public CustomerDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable(EnvironmentVariable);
        if (string.IsNullOrWhiteSpace(connection))
        {
            connection = FakeConnection;
        }

        var options = new DbContextOptionsBuilder<CustomerDbContext>()
            .UseNpgsql(connection)
            .Options;
        return new CustomerDbContext(options);
    }
}
