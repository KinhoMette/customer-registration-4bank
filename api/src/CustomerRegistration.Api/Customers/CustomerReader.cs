using CustomerRegistration.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace CustomerRegistration.Api.Customers;

// Reads one customer. The query selects only the columns the masked response needs, so the SSN
// and ID number ciphertext, the hash, the ID last 4, and the consent records are never loaded.
public sealed class CustomerReader(CustomerDbContext db) : ICustomerReader
{
    public async Task<CustomerResponse?> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        var row = await db.Customers
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new Row(
                c.Id, c.CreatedAtUtc, c.GivenName, c.MiddleName, c.FamilyName, c.Suffix, c.DateOfBirth,
                c.SsnLast4, c.Email, c.PhoneE164, c.Street, c.Unit, c.City, c.State, c.Zip, c.AddressStartDate,
                c.HousingStatus, c.MonthlyHousingPayment, c.EmploymentStatus, c.EmployerName, c.JobTitle,
                c.EmploymentStartDate, c.GrossAnnualIncome, c.IdType, c.IdIssuingAuthority, c.IdExpirationDate))
            .SingleOrDefaultAsync(cancellationToken);

        if (row is null) return null;

        return new CustomerResponse(
            row.Id,
            new DateTimeOffset(DateTime.SpecifyKind(row.CreatedAtUtc, DateTimeKind.Utc)),
            new PersonName(row.GivenName, row.MiddleName, row.FamilyName, row.Suffix),
            row.DateOfBirth,
            row.SsnLast4,
            row.Email,
            row.PhoneE164,
            new AddressRequest(row.Street, row.Unit, row.City, row.State, row.Zip, row.AddressStartDate),
            new HousingRequest(row.HousingStatus, row.MonthlyHousingPayment),
            new EmploymentRequest(row.EmploymentStatus, row.EmployerName, row.JobTitle, row.EmploymentStartDate),
            row.GrossAnnualIncome,
            new GovernmentIdResponse(row.IdType, row.IdIssuingAuthority, row.IdExpirationDate));
    }

    private sealed record Row(
        Guid Id, DateTime CreatedAtUtc, string GivenName, string? MiddleName, string FamilyName, string? Suffix,
        DateOnly DateOfBirth, string SsnLast4, string Email, string PhoneE164, string Street, string? Unit,
        string City, string State, string Zip, DateOnly AddressStartDate, HousingStatus HousingStatus,
        decimal? MonthlyHousingPayment, EmploymentStatus EmploymentStatus, string? EmployerName, string? JobTitle,
        DateOnly? EmploymentStartDate, decimal GrossAnnualIncome, GovernmentIdType IdType,
        string IdIssuingAuthority, DateOnly IdExpirationDate);
}
