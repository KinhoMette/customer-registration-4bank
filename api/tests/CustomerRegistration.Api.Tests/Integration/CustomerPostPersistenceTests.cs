using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CustomerRegistration.Api.Customers;
using CustomerRegistration.Api.Data;
using CustomerRegistration.Api.Tests.Support;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RequestBuilder = CustomerRegistration.Api.Tests.Support.RequestBuilder;

namespace CustomerRegistration.Api.Tests.Integration;

// Task 8.1 part B. Needs PostgreSQL: every test is SKIPPED unless CUSTOMER_REGISTRATION_TEST_DB is set.
// The constructor must not touch the database, because skipped tests are still constructed.
public sealed class CustomerPostPersistenceTests(TestDatabase database) : IClassFixture<TestDatabase>, IDisposable
{
    private const string Url = "/api/v1/customers";
    private static readonly IPAddress ClientIp = IPAddress.Parse("203.0.113.9");
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    private WebApplicationFactoryHolder? _holder;

    public void Dispose() => _holder?.Dispose();

    private WebApplicationFactoryHolder Host => _holder ??= new WebApplicationFactoryHolder(database.ConnectionString);

    // Sets the socket address the way Kestrel would. TestServer leaves it null otherwise.
    private sealed class RemoteIpStartupFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use(async (context, nextMiddleware) =>
            {
                context.Connection.RemoteIpAddress = ClientIp;
                await nextMiddleware();
            });
            next(app);
        };
    }

    private sealed class WebApplicationFactoryHolder : IDisposable
    {
        private readonly TestApiFactory _root;
        public readonly Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> Factory;

        public WebApplicationFactoryHolder(string connectionString)
        {
            _root = new TestApiFactory(connectionString);
            Factory = _root.WithWebHostBuilder(b =>
                b.ConfigureServices(s => s.AddSingleton<IStartupFilter, RemoteIpStartupFilter>()));
        }

        public void Dispose()
        {
            Factory.Dispose();
            _root.Dispose();
        }
    }

    private static string NewSsn()
    {
        var r = Random.Shared;
        return $"{r.Next(100, 666)}-{r.Next(10, 100)}-{r.Next(1000, 10000)}";
    }

    private static CreateCustomerRequest NewRequest(string ssn, string idNumber = "TX90817265") =>
        RequestBuilder.Valid().WithSsn(ssn).WithIdNumber(idNumber);

    private async Task<T> WithDb<T>(Func<CustomerDbContext, Task<T>> action)
    {
        await using var scope = Host.Factory.Services.CreateAsyncScope();
        return await action(scope.ServiceProvider.GetRequiredService<CustomerDbContext>());
    }

    [DatabaseFact]
    public async Task Post_returns_201_and_stores_customer_with_one_consent_row()
    {
        var ssn = NewSsn();
        using var client = Host.Factory.CreateClient();
        client.DefaultRequestHeaders.UserAgent.ParseAdd("PersistenceTest/1.0");
        client.DefaultRequestHeaders.Add("X-Forwarded-For", "198.51.100.77");

        var before = DateTime.UtcNow.AddSeconds(-5);
        var response = await client.PostAsJsonAsync(Url, NewRequest(ssn), Web);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var raw = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain(ssn, raw);
        Assert.DoesNotContain("TX90817265", raw);
        var body = JsonSerializer.Deserialize<CustomerResponse>(raw, Web)!;
        Assert.Equal(ssn[^4..], body.SsnLast4);
        Assert.Equal($"/api/v1/customers/{body.Id}", response.Headers.Location!.OriginalString);

        var (customerCount, consents) = await WithDb(async db => (
            await db.Customers.CountAsync(c => c.Id == body.Id),
            await db.ConsentRecords.Where(c => c.CustomerId == body.Id).ToListAsync()));

        Assert.Equal(1, customerCount);
        var consent = Assert.Single(consents);
        Assert.Equal(ClientIp, consent.IpAddress); // socket address, not X-Forwarded-For
        Assert.Equal("PersistenceTest/1.0", consent.UserAgent);
        Assert.True(consent.AcceptedAtUtc >= before && consent.AcceptedAtUtc <= DateTime.UtcNow.AddSeconds(5));
        Assert.Equal("CREDIT_INQUIRY", consent.ConsentType);
    }

    [DatabaseFact]
    public async Task Stored_ciphertext_columns_are_not_plaintext_and_differ_from_each_other()
    {
        var ssn = NewSsn();
        using var client = Host.Factory.CreateClient();
        var response = await client.PostAsJsonAsync(Url, NewRequest(ssn), Web);
        var id = (await response.Content.ReadFromJsonAsync<CustomerResponse>(Web))!.Id;

        var customer = await WithDb(db => db.Customers.AsNoTracking().SingleAsync(c => c.Id == id));

        Assert.NotEqual(System.Text.Encoding.UTF8.GetBytes(ssn), customer.SsnEncrypted);
        Assert.NotEqual(customer.SsnEncrypted, customer.IdNumberEncrypted);
        Assert.DoesNotContain(ssn, System.Text.Encoding.UTF8.GetString(customer.SsnEncrypted));
        Assert.DoesNotContain("TX90817265", System.Text.Encoding.UTF8.GetString(customer.IdNumberEncrypted));
        Assert.Equal(32, customer.SsnHmac.Length);
        Assert.Equal(ssn[^4..], customer.SsnLast4);
        Assert.Equal("7265", customer.IdNumberLast4);
    }

    [DatabaseFact]
    public async Task Duplicate_ssn_returns_409_and_leaves_no_partial_rows()
    {
        var ssn = NewSsn();
        using var client = Host.Factory.CreateClient();
        var first = await client.PostAsJsonAsync(Url, NewRequest(ssn), Web);
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        var (customersBefore, consentsBefore) = await Counts();
        var second = await client.PostAsJsonAsync(Url, NewRequest(ssn, "TX11112222"), Web);
        var (customersAfter, consentsAfter) = await Counts();

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        var raw = await second.Content.ReadAsStringAsync();
        Assert.DoesNotContain(ssn, raw);
        Assert.Equal(customersBefore, customersAfter);
        Assert.Equal(consentsBefore, consentsAfter);
    }

    [DatabaseFact]
    public async Task Concurrent_duplicate_submits_give_one_201_and_the_rest_409()
    {
        var ssn = NewSsn();
        using var client = Host.Factory.CreateClient();

        var responses = await Task.WhenAll(Enumerable.Range(0, 8)
            .Select(_ => client.PostAsJsonAsync(Url, NewRequest(ssn), Web)));

        Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.Equal(7, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));

        var hash = new SsnHasherForTests(Host.Factory.Services).Hash(ssn);
        var (customers, consents) = await WithDb(async db => (
            await db.Customers.CountAsync(c => c.SsnHmac == hash),
            await db.ConsentRecords.CountAsync(c => c.Customer!.SsnHmac == hash)));
        Assert.Equal(1, customers);
        Assert.Equal(1, consents);
    }

    [DatabaseFact]
    public async Task Database_holds_no_plaintext_ssn_or_id_number()
    {
        var ssn = NewSsn();
        const string idNumber = "TX90817265";
        using var client = Host.Factory.CreateClient();
        var response = await client.PostAsJsonAsync(Url, NewRequest(ssn, idNumber), Web);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var rows = await WithDb(async db =>
        {
            var customers = await db.Database
                .SqlQueryRaw<string>("SELECT c::text AS \"Value\" FROM customers c").ToListAsync();
            var consents = await db.Database
                .SqlQueryRaw<string>("SELECT c::text AS \"Value\" FROM consent_records c").ToListAsync();
            return customers.Concat(consents).ToList();
        });

        Assert.NotEmpty(rows);
        Assert.All(rows, row =>
        {
            Assert.DoesNotContain(ssn, row);
            Assert.DoesNotContain(ssn.Replace("-", ""), row);
            Assert.DoesNotContain(idNumber, row);
        });
    }

    private Task<(int Customers, int Consents)> Counts() => WithDb(async db =>
        (await db.Customers.CountAsync(), await db.ConsentRecords.CountAsync()));

    // Resolves the hasher the host uses, so the test computes the same HMAC.
    private sealed class SsnHasherForTests(IServiceProvider services)
    {
        public byte[] Hash(string ssn) =>
            services.GetRequiredService<CustomerRegistration.Api.Security.ISsnHasher>().Hash(ssn);
    }
}
