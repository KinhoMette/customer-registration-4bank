using CustomerRegistration.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Infrastructure.Internal;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CustomerRegistration.Api.Tests.Unit.Data;

// Model checks only. No database connection is opened.
public class CustomerModelTests
{
    private static IModel BuildModel()
    {
        var options = new DbContextOptionsBuilder<CustomerDbContext>()
            .UseNpgsql("Host=design-time.invalid;Database=customer_registration")
            .Options;
        using var context = new CustomerDbContext(options);
        return context.GetService<IDesignTimeModel>().Model;
    }

    private static IProperty Column(IModel model, Type entity, string column) =>
        model.FindEntityType(entity)!.GetProperties().Single(p => p.GetColumnName() == column);

    [Fact]
    public void Tables_use_snake_case_names()
    {
        var model = BuildModel();
        Assert.Equal("customers", model.FindEntityType(typeof(Customer))!.GetTableName());
        Assert.Equal("consent_records", model.FindEntityType(typeof(ConsentRecord))!.GetTableName());
    }

    [Theory]
    [InlineData("ssn_encrypted", "bytea")]
    [InlineData("id_number_encrypted", "bytea")]
    [InlineData("ssn_hmac", "bytea")]
    [InlineData("ssn_last4", "char(4)")]
    [InlineData("id_number_last4", "char(4)")]
    [InlineData("phone_e164", null)]
    [InlineData("date_of_birth", "date")]
    [InlineData("address_start_date", "date")]
    [InlineData("employment_start_date", "date")]
    [InlineData("id_expiration_date", "date")]
    [InlineData("created_at_utc", "timestamp with time zone")]
    [InlineData("monthly_housing_payment", "numeric(12,2)")]
    [InlineData("gross_annual_income", "numeric(12,2)")]
    [InlineData("housing_status", "text")]
    [InlineData("employment_status", "text")]
    [InlineData("id_type", "text")]
    public void Customer_columns_have_design_names_and_types(string column, string? type)
    {
        var property = Column(BuildModel(), typeof(Customer), column);
        if (type is not null)
        {
            Assert.Equal(type, property.GetColumnType());
        }
    }

    [Fact]
    public void Ssn_hmac_has_unique_index()
    {
        var entity = BuildModel().FindEntityType(typeof(Customer))!;
        var index = entity.GetIndexes().Single(i => i.Properties.Single().GetColumnName() == "ssn_hmac");
        Assert.True(index.IsUnique);
    }

    [Fact]
    public void Enums_are_stored_as_text()
    {
        var property = Column(BuildModel(), typeof(Customer), "housing_status");
        Assert.Equal(typeof(string), property.GetProviderClrType());
    }

    [Fact]
    public void Consent_record_has_timestamp_ip_and_foreign_key_to_customer()
    {
        var model = BuildModel();
        Assert.Equal("timestamp with time zone", Column(model, typeof(ConsentRecord), "accepted_at_utc").GetColumnType());
        Assert.Equal("inet", Column(model, typeof(ConsentRecord), "ip_address").GetColumnType());
        Assert.Equal("character varying(256)", Column(model, typeof(ConsentRecord), "user_agent").GetColumnType());

        var fk = model.FindEntityType(typeof(ConsentRecord))!.GetForeignKeys().Single();
        Assert.Equal(typeof(Customer), fk.PrincipalEntityType.ClrType);
        Assert.Equal("customer_id", fk.Properties.Single().GetColumnName());
    }

    [Fact]
    public void Sensitive_data_logging_is_off()
    {
        var provider = new ServiceCollection()
            .AddCustomerData(new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:CustomerRegistration"] = "Host=design-time.invalid;Database=x",
                })
                .Build())
            .BuildServiceProvider();
        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<CustomerDbContext>();
        var core = context.GetService<IDbContextOptions>().FindExtension<CoreOptionsExtension>();
        Assert.False(core!.IsSensitiveDataLoggingEnabled);
        Assert.False(core.DetailedErrorsEnabled);
    }

    [Fact]
    public void Missing_connection_string_fails_only_when_the_context_is_resolved()
    {
        var provider = new ServiceCollection()
            .AddCustomerData(new ConfigurationBuilder().Build())
            .BuildServiceProvider();
        using var scope = provider.CreateScope();
        Assert.Throws<InvalidOperationException>(() => scope.ServiceProvider.GetRequiredService<CustomerDbContext>());
    }
}

