using System.Text;
using Microsoft.EntityFrameworkCore;

namespace CustomerRegistration.Api.Data;

public class CustomerDbContext(DbContextOptions<CustomerDbContext> options) : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<ConsentRecord> ConsentRecords => Set<ConsentRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Customer>(e =>
        {
            e.ToTable("customers");
            e.HasKey(x => x.Id).HasName("pk_customers");
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.CreatedAtUtc).HasColumnType("timestamp with time zone");
            e.Property(x => x.DateOfBirth).HasColumnType("date");
            e.Property(x => x.AddressStartDate).HasColumnType("date");
            e.Property(x => x.EmploymentStartDate).HasColumnType("date");
            e.Property(x => x.IdExpirationDate).HasColumnType("date");

            e.Property(x => x.SsnEncrypted).HasColumnType("bytea");
            e.Property(x => x.IdNumberEncrypted).HasColumnType("bytea");
            e.Property(x => x.SsnHmac).HasColumnType("bytea");
            e.Property(x => x.SsnLast4).HasColumnType("char(4)");
            e.Property(x => x.IdNumberLast4).HasColumnType("char(4)");
            e.HasIndex(x => x.SsnHmac).IsUnique().HasDatabaseName("ux_customers_ssn_hmac");
            e.ToTable(t => t.HasCheckConstraint("ck_customers_ssn_hmac_length", "octet_length(ssn_hmac) = 32"));

            e.Property(x => x.MonthlyHousingPayment).HasColumnType("numeric(12,2)");
            e.Property(x => x.GrossAnnualIncome).HasColumnType("numeric(12,2)");

            e.Property(x => x.HousingStatus).HasConversion<string>().HasColumnType("text");
            e.Property(x => x.EmploymentStatus).HasConversion<string>().HasColumnType("text");
            e.Property(x => x.IdType).HasConversion<string>().HasColumnType("text");
        });

        modelBuilder.Entity<ConsentRecord>(e =>
        {
            e.ToTable("consent_records");
            e.HasKey(x => x.Id).HasName("pk_consent_records");
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.ConsentType).HasColumnType("text");
            e.Property(x => x.ConsentVersion).HasColumnType("text");
            e.Property(x => x.AcceptedAtUtc).HasColumnType("timestamp with time zone");
            e.Property(x => x.IpAddress).HasColumnType("inet");
            e.Property(x => x.UserAgent).HasColumnType("character varying(256)");
            e.HasOne(x => x.Customer)
                .WithMany(c => c.ConsentRecords)
                .HasForeignKey(x => x.CustomerId)
                .HasConstraintName("fk_consent_records_customers_customer_id")
                .OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.CustomerId).HasDatabaseName("ix_consent_records_customer_id");
        });

        // snake_case column names (table, key, and index names are set explicitly above).
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties())
            {
                property.SetColumnName(ToSnakeCase(property.Name));
            }
        }
    }

    // "PhoneE164" -> "phone_e164", "SsnLast4" -> "ssn_last4", "CreatedAtUtc" -> "created_at_utc".
    internal static string ToSnakeCase(string name)
    {
        var sb = new StringBuilder(name.Length + 4);
        for (var i = 0; i < name.Length; i++)
        {
            var c = name[i];
            if (char.IsUpper(c) && i > 0 && !char.IsUpper(name[i - 1]))
            {
                sb.Append('_');
            }
            sb.Append(char.ToLowerInvariant(c));
        }
        return sb.ToString();
    }
}
