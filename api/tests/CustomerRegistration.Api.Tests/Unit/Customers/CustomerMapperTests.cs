using System.Net;
using System.Text.Json;
using CustomerRegistration.Api.Customers;
using CustomerRegistration.Api.Security;
using CustomerRegistration.Api.Tests.Support;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Microsoft.Extensions.Options;

namespace CustomerRegistration.Api.Tests.Unit.Customers;

// Task 8.1 part B. Pure mapping and masking logic. No database.
public sealed class CustomerMapperTests
{
    private static readonly DateTime Now = new(2025, 6, 15, 12, 0, 0, DateTimeKind.Utc);

    private static readonly CryptoOptions Keys = new()
    {
        EncryptionKey = TestKeys.NewKey(),
        HmacKey = TestKeys.NewKey(),
    };

    private readonly SsnHasher _hasher = new(Options.Create(Keys));
    private readonly SensitiveDataProtector _protector = new(Options.Create(Keys));

    private CustomerRegistration.Api.Data.Customer Build(CreateCustomerRequest? request = null, IPAddress? ip = null, string? ua = "UnitTest/1.0") =>
        CustomerMapper.ToCustomer(
            request ?? RequestBuilder.Valid(), _hasher, _protector, ip ?? IPAddress.Parse("203.0.113.7"), ua, Now);

    [Fact]
    public void ToCustomer_sets_hash_last4_and_ciphertext_for_ssn_and_id()
    {
        var customer = Build();

        Assert.Equal(_hasher.Hash(RequestBuilder.ValidSsn), customer.SsnHmac);
        Assert.Equal("4321", customer.SsnLast4);
        Assert.Equal("0000", customer.IdNumberLast4);
        Assert.Equal(RequestBuilder.ValidSsn, _protector.Unprotect(customer.SsnEncrypted));
        Assert.Equal("00000000", _protector.Unprotect(customer.IdNumberEncrypted));
        Assert.NotEqual(customer.SsnEncrypted, customer.IdNumberEncrypted);
    }

    [Fact]
    public void ToCustomer_ciphertext_does_not_contain_plaintext()
    {
        var customer = Build();

        Assert.DoesNotContain(RequestBuilder.ValidSsn, System.Text.Encoding.UTF8.GetString(customer.SsnEncrypted));
        Assert.DoesNotContain("00000000", System.Text.Encoding.UTF8.GetString(customer.IdNumberEncrypted));
    }

    [Fact]
    public void ToCustomer_builds_one_consent_record_with_server_values()
    {
        var customer = Build(ip: IPAddress.Parse("203.0.113.7"), ua: "UnitTest/1.0");

        var consent = Assert.Single(customer.ConsentRecords);
        Assert.Equal(customer.Id, consent.CustomerId);
        Assert.Equal("CREDIT_INQUIRY", consent.ConsentType);
        Assert.Equal("consent-v0-placeholder", consent.ConsentVersion);
        Assert.Equal(Now, consent.AcceptedAtUtc);
        Assert.Equal(Now, customer.CreatedAtUtc);
        Assert.Equal(IPAddress.Parse("203.0.113.7"), consent.IpAddress);
        Assert.Equal("UnitTest/1.0", consent.UserAgent);
    }

    [Fact]
    public void ToCustomer_stores_ipv4_mapped_address_as_ipv4()
    {
        var customer = Build(ip: IPAddress.Parse("203.0.113.7").MapToIPv6());

        Assert.Equal(IPAddress.Parse("203.0.113.7"), customer.ConsentRecords[0].IpAddress);
    }

    [Fact]
    public void TruncateUserAgent_cuts_to_column_length_and_keeps_surrogate_pairs_whole()
    {
        var longAgent = new string('a', 300);
        Assert.Equal(256, CustomerMapper.TruncateUserAgent(longAgent)!.Length);

        var withPair = new string('a', 255) + "\U0001F600" + "tail";
        var cut = CustomerMapper.TruncateUserAgent(withPair)!;
        Assert.Equal(255, cut.Length);
        Assert.False(char.IsHighSurrogate(cut[^1]));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void TruncateUserAgent_stores_missing_value_as_null(string? value) =>
        Assert.Null(CustomerMapper.TruncateUserAgent(value));

    [Fact]
    public void ToResponse_is_masked_and_has_no_sensitive_or_internal_fields()
    {
        var customer = Build();

        var response = CustomerMapper.ToResponse(customer);
        var json = JsonSerializer.Serialize(response, new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Assert.Equal("4321", response.SsnLast4);
        Assert.Equal(customer.Id, response.Id);
        Assert.Equal(TimeSpan.Zero, response.CreatedAtUtc.Offset);
        Assert.DoesNotContain(RequestBuilder.ValidSsn, json);
        Assert.DoesNotContain("00000000", json);
        foreach (var forbidden in new[] { "consent", "hmac", "encrypted", "ipAddress", "userAgent", "number" })
        {
            Assert.DoesNotContain(forbidden, json, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void ToResponse_round_trips_request_fields()
    {
        var request = RequestBuilder.Valid();
        var response = CustomerMapper.ToResponse(Build(request));

        Assert.Equal(request.Name, response.Name);
        Assert.Equal(request.DateOfBirth, response.DateOfBirth);
        Assert.Equal(request.Email, response.Email);
        Assert.Equal(request.Phone, response.Phone);
        Assert.Equal(request.Address, response.Address);
        Assert.Equal(request.Housing, response.Housing);
        Assert.Equal(request.Employment, response.Employment);
        Assert.Equal(request.GrossAnnualIncome, response.GrossAnnualIncome);
        Assert.Equal(request.GovernmentId!.Type, response.GovernmentId.Type);
        Assert.Equal(request.GovernmentId.ExpirationDate, response.GovernmentId.ExpirationDate);
    }

    [Fact]
    public void IsSsnDuplicate_matches_only_the_ssn_unique_constraint()
    {
        static DbUpdateException Wrap(string sqlState, string constraint) =>
            new("save failed", new PostgresException("m", "ERROR", "ERROR", sqlState, constraintName: constraint));

        Assert.True(CustomerRegistrationService.IsSsnDuplicate(Wrap("23505", "ux_customers_ssn_hmac")));
        Assert.False(CustomerRegistrationService.IsSsnDuplicate(Wrap("23505", "pk_customers")));
        Assert.False(CustomerRegistrationService.IsSsnDuplicate(Wrap("23503", "ux_customers_ssn_hmac")));
        Assert.False(CustomerRegistrationService.IsSsnDuplicate(new DbUpdateException("x", new InvalidOperationException())));
    }
}
