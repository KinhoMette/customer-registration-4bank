using Microsoft.EntityFrameworkCore;

namespace CustomerRegistration.Api.Data;

public static class CustomerDataExtensions
{
    // The connection string is read when the DbContext is first created, not at startup.
    // No connection is opened here. Sensitive data logging is never enabled.
    public static IServiceCollection AddCustomerData(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<CustomerDbContext>(options =>
        {
            var connection = configuration.GetConnectionString("CustomerRegistration")
                ?? configuration.GetConnectionString("Default")
                ?? throw new InvalidOperationException(
                    "Connection string 'CustomerRegistration' (or 'Default') is not configured.");
            options.UseNpgsql(connection);
        });
        return services;
    }
}
