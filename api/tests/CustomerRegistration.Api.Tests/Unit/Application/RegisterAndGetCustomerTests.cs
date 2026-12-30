using System.Net;
using System.Text;
using CustomerRegistration.Api.Application;
using CustomerRegistration.Api.Customers;
using CustomerRegistration.Api.Customers.Validation;
using CustomerRegistration.Api.Domain.Common;
using CustomerRegistration.Api.Domain.Customers;
using CustomerRegistration.Api.Domain.Customers.ValueObjects;
using CustomerRegistration.Api.Tests.Support;
using Customer = CustomerRegistration.Api.Domain.Customers.Customer;
using DomainError = CustomerRegistration.Api.Domain.Common.DomainError;

namespace CustomerRegistration.Api.Tests.Unit.ApplicationLayer;

// Use case tests for task 17.2. In-memory fakes only: no database, no real crypto.
public class RegisterAndGetCustomerTests
{
    private sealed class FakeHasher : ISsnHasher
    {
        public List<string> Inputs { get; } = [];

        public byte[] Hash(string normalizedSsn)
        {
            Inputs.Add(normalizedSsn);
            return Encoding.UTF8.GetBytes("hmac:" + normalizedSsn);
        }
    }

    private sealed class FakeProtector : ISensitiveDataProtector
    {
        public byte[] Protect(string plaintext) => Encoding.UTF8.GetBytes("enc:" + plaintext);

        public string Unprotect(byte[] payload) => Encoding.UTF8.GetString(payload)["enc:".Length..];
    }

    private sealed class FakeRepository : ICustomerRepository
    {
        public List<(Customer Customer, ProtectedCustomerData Data)> Added { get; } = [];
        public AddCustomerOutcome NextOutcome { get; set; } = AddCustomerOutcome.Added;

        public Task<AddCustomerOutcome> AddAsync(
            Customer customer, ProtectedCustomerData protectedData, CancellationToken cancellationToken)
        {
            if (NextOutcome == AddCustomerOutcome.Added) Added.Add((customer, protectedData));
            return Task.FromResult(NextOutcome);
        }

        public Task<CustomerView?> FindAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(Added.Where(a => a.Customer.Id == id).Select(a => CustomerView.From(a.Customer))
                .FirstOrDefault());
    }

    private readonly FakeRepository _repository = new();
    private readonly FakeHasher _hasher = new();

    private RegisterCustomer CreateUseCase() =>
        new(_repository, _hasher, new FakeProtector(), new FixedTimeProvider(RequestBuilder.ClockT));

    private static RegisterCustomerCommand Command(
        CreateCustomerRequest request, string? userAgent = "test-agent", IPAddress? ip = null) =>
        new(
            CustomerRequestValidator.ToDomain(CustomerRequestNormalizer.Normalize(request)),
            ip ?? IPAddress.Parse("203.0.113.7"),
            userAgent);

    [Fact]
    public async Task Valid_registration_stores_one_customer_with_one_consent_and_returns_a_masked_view()
    {
        var result = await CreateUseCase().ExecuteAsync(Command(RequestBuilder.Valid()));

        Assert.Equal(RegisterCustomerStatus.Created, result.Status);
        var (customer, _) = Assert.Single(_repository.Added);
        var consent = Assert.Single(customer.ConsentRecords);
        Assert.Equal("203.0.113.7", consent.IpAddress);
        Assert.Equal("test-agent", consent.UserAgent);
        Assert.Equal(RequestBuilder.ClockT.UtcDateTime, consent.AcceptedAtUtc);

        var view = result.Customer!;
        Assert.Equal(customer.Id, view.Id);
        Assert.Equal("4321", view.SsnLast4);
        Assert.Equal("Michael", view.Name.GivenName);
        Assert.Equal(RequestBuilder.ClockT.UtcDateTime, view.CreatedAtUtc);
    }

    [Fact]
    public async Task Validation_errors_are_returned_in_order_and_nothing_is_saved()
    {
        var request = RequestBuilder.Valid().WithGivenName(null).WithEmail("not-an-email").WithConsent(false);

        var result = await CreateUseCase().ExecuteAsync(Command(request));

        Assert.Equal(RegisterCustomerStatus.ValidationFailed, result.Status);
        Assert.Null(result.Customer);
        Assert.Equal(
            [new DomainError("name.givenName", CustomerErrorCodes.FieldRequired),
             new DomainError("email", CustomerErrorCodes.EmailInvalid),
             new DomainError("creditInquiryConsent", CustomerErrorCodes.ConsentRequired)],
            result.Errors);
        Assert.Empty(_repository.Added);
        Assert.Empty(_hasher.Inputs);
    }

    [Fact]
    public async Task Duplicate_reported_by_the_repository_is_returned_without_a_view()
    {
        _repository.NextOutcome = AddCustomerOutcome.Duplicate;

        var result = await CreateUseCase().ExecuteAsync(Command(RequestBuilder.Valid()));

        Assert.Equal(RegisterCustomerStatus.Duplicate, result.Status);
        Assert.Null(result.Customer);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public async Task Hash_is_computed_from_the_normalized_ssn_and_ciphertexts_go_to_the_repository()
    {
        var request = RequestBuilder.Valid().WithSsn("  " + RequestBuilder.ValidSsn + "  ").WithIdNumber(" ab 12 34 ");

        var result = await CreateUseCase().ExecuteAsync(Command(request));

        Assert.Equal(RegisterCustomerStatus.Created, result.Status);
        Assert.Equal([RequestBuilder.ValidSsn], _hasher.Inputs);

        var (_, data) = Assert.Single(_repository.Added);
        Assert.Equal("hmac:" + RequestBuilder.ValidSsn, Encoding.UTF8.GetString(data.SsnHmac));
        Assert.Equal("enc:" + RequestBuilder.ValidSsn, Encoding.UTF8.GetString(data.SsnEncrypted));
        Assert.Equal("enc:AB1234", Encoding.UTF8.GetString(data.IdNumberEncrypted));
    }

    [Fact]
    public async Task The_view_never_contains_the_full_ssn_or_the_id_number()
    {
        var request = RequestBuilder.Valid().WithIdNumber("AB123456");

        var result = await CreateUseCase().ExecuteAsync(Command(request));

        var text = result.Customer!.ToString() + string.Join('|', result.Customer.GetType().GetProperties()
            .Select(p => p.GetValue(result.Customer)?.ToString()));
        Assert.DoesNotContain(RequestBuilder.ValidSsn, text);
        Assert.DoesNotContain("987-65", text);
        Assert.DoesNotContain("AB123456", text);
    }

    [Fact]
    public async Task Ipv4_mapped_address_is_stored_as_plain_ipv4_and_long_user_agent_is_truncated()
    {
        var longAgent = new string('a', 300);

        await CreateUseCase().ExecuteAsync(
            Command(RequestBuilder.Valid(), longAgent, IPAddress.Parse("::ffff:203.0.113.9")));

        var consent = Assert.Single(Assert.Single(_repository.Added).Customer.ConsentRecords);
        Assert.Equal("203.0.113.9", consent.IpAddress);
        Assert.Equal(256, consent.UserAgent!.Length);
    }

    [Fact]
    public async Task GetCustomer_returns_the_view_when_found_and_null_when_not_found()
    {
        var created = await CreateUseCase().ExecuteAsync(Command(RequestBuilder.Valid()));
        var get = new GetCustomer(_repository);

        var found = await get.ExecuteAsync(created.Customer!.Id);
        var missing = await get.ExecuteAsync(Guid.Empty);

        Assert.Equal(created.Customer, found);
        Assert.Null(missing);
    }
}
