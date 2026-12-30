using System.Net;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using CustomerRegistration.Api.Customers;
using CustomerErrorCodes = CustomerRegistration.Api.Domain.Customers.CustomerErrorCodes;
using DomainError = CustomerRegistration.Api.Domain.Common.DomainError;
using CustomerRegistration.Api.Tests.Support;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using YamlDotNet.RepresentationModel;
using RequestBuilder = CustomerRegistration.Api.Tests.Support.RequestBuilder;

namespace CustomerRegistration.Api.Tests.Integration;

/// <summary>
/// Task 9.3. Compares docs/api/openapi.yaml (frozen) with the running API: routes, operations,
/// status codes, content types, JSON property names, and error codes. No database is used:
/// the registration service and the reader are stubs. Requirements 12.1, 12.2.
/// </summary>
public sealed class ContractDriftTests : IDisposable
{
    private const string CustomersUrl = "/api/v1/customers";
    private static readonly Guid KnownId = Guid.Parse("3f2c9a1e-5b7d-4c8e-9a10-1b2c3d4e5f60");

    // The same options the API binds requests with (CustomerEndpoints.BindingOptions).
    private static readonly JsonSerializerOptions ApiOptions = new(JsonSerializerDefaults.Web)
    {
        NumberHandling = JsonNumberHandling.Strict,
    };

    private static readonly string[] HttpMethodKeys = ["get", "post", "put", "delete", "patch", "head", "options"];

    private readonly YamlMappingNode _contract = ContractFile.LoadRoot();
    private readonly StubService _service = new();
    private readonly StubReader _reader = new();
    private readonly WebApplicationFactory<Program> _factory;

    public ContractDriftTests()
    {
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.AddSingleton<ICustomerRegistrationService>(_service);
                services.AddSingleton<ICustomerReader>(_reader);
            }));
    }

    public void Dispose() => _factory.Dispose();

    // ---------- Routes and operations ----------

    [Fact]
    public void Contract_operations_and_api_routes_are_the_same_set()
    {
        var contractOps = ContractOperations().Select(o => $"{o.Method} {o.Path}").OrderBy(x => x).ToList();

        var dataSource = _factory.Services.GetRequiredService<EndpointDataSource>();
        var apiOps = dataSource.Endpoints.OfType<RouteEndpoint>()
            .SelectMany(e => (e.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? ["(any)"])
                .Select(m => $"{m.ToLowerInvariant()} {e.RoutePattern.RawText}"))
            .OrderBy(x => x).ToList();

        Assert.NotEmpty(contractOps);
        var missingInApi = contractOps.Except(apiOps).ToList();
        var missingInContract = apiOps.Except(contractOps).ToList();
        Assert.True(missingInApi.Count == 0, "In openapi.yaml but not in the API: " + string.Join(", ", missingInApi));
        Assert.True(missingInContract.Count == 0,
            "In the API but not in openapi.yaml: " + string.Join(", ", missingInContract));
    }

    // ---------- Status codes and content types ----------

    [Fact]
    public async Task Every_documented_status_can_be_produced_with_the_documented_content_type()
    {
        var produced = new Dictionary<string, HttpResponseMessage>();
        try
        {
            produced["post 201"] = await Post(ValidJson());
            produced["post 400"] = await Post(WithEmail(ValidJson(), "not-an-email"));
            produced["post 413"] = await Post(Padded(ValidJson()));
            produced["post 415"] = await PostRaw(ValidJson().ToJsonString(), "text/plain");
            _service.Result = new RegistrationResult.Duplicate();
            produced["post 409"] = await Post(ValidJson());
            _service.Result = null;

            produced["get 200"] = await Get(KnownId.ToString());
            produced["get 400"] = await Get("not-a-guid");
            produced["get 404"] = await Get("00000000-0000-0000-0000-000000000000");

            foreach (var (method, path) in ContractOperations().Select(o => (o.Method, o.Path)))
            {
                foreach (var (status, contentTypes) in DocumentedResponses(method, path))
                {
                    Assert.True(produced.TryGetValue($"{method} {status}", out var response),
                        $"{method} {path}: documented status {status} was not produced by the test.");
                    Assert.Equal(status, (int)response!.StatusCode);
                    Assert.Contains(response.Content.Headers.ContentType?.MediaType ?? "", contentTypes);
                }
            }

            // Nothing the API produced is undocumented (500 is checked in its own test).
            foreach (var key in produced.Keys)
            {
                var parts = key.Split(' ');
                var documented = ContractOperations().Where(o => o.Method == parts[0])
                    .SelectMany(o => DocumentedResponses(o.Method, o.Path)).Select(r => r.Status);
                Assert.Contains(int.Parse(parts[1]), documented);
            }

            // Documented headers.
            Assert.Equal("no-store", produced["post 201"].Headers.CacheControl?.ToString());
            Assert.Equal("no-store", produced["get 200"].Headers.CacheControl?.ToString());
            Assert.Equal($"{CustomersUrl}/{StubService.CustomerId}", produced["post 201"].Headers.Location?.OriginalString);
        }
        finally
        {
            foreach (var response in produced.Values) response.Dispose();
        }
    }

    [Fact]
    public async Task Unhandled_errors_return_a_500_problem_that_matches_the_Problem_schema()
    {
        _service.Throw = true;
        _reader.Throw = true;

        foreach (var response in new[] { await Post(ValidJson()), await Get(KnownId.ToString()) })
        {
            using (response)
            {
                var raw = await response.Content.ReadAsStringAsync();
                Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
                Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
                using var doc = JsonDocument.Parse(raw);
                AssertShape(doc.RootElement, Schema("Problem"), "500 body");
                Assert.Equal(500, doc.RootElement.GetProperty("status").GetInt32());
                Assert.DoesNotContain("drift-test-secret", raw);
            }
        }
    }

    // ---------- Response property names ----------

    [Fact]
    public async Task Created_and_found_customer_bodies_match_the_CustomerResponse_schema()
    {
        using var created = await Post(ValidJson());
        using var found = await Get(KnownId.ToString());

        foreach (var (name, response) in new[] { ("201", created), ("200", found) })
        {
            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            AssertShape(doc.RootElement, Schema("CustomerResponse"), $"{name} body");
        }
    }

    [Fact]
    public async Task Validation_problem_body_matches_the_ValidationProblem_schema()
    {
        using var response = await Post(WithEmail(ValidJson(), "not-an-email"));
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        AssertShape(doc.RootElement, Schema("ValidationProblem"), "400 body");
        Assert.NotEmpty(doc.RootElement.GetProperty("errors").EnumerateArray());
    }

    [Fact]
    public async Task Problem_bodies_for_404_409_413_415_and_get_400_match_the_Problem_schema()
    {
        _service.Result = new RegistrationResult.Duplicate();
        var responses = new[]
        {
            await Get("00000000-0000-0000-0000-000000000000"),
            await Get("not-a-guid"),
            await Post(ValidJson()),
            await Post(Padded(ValidJson())),
            await PostRaw(ValidJson().ToJsonString(), "text/plain"),
        };

        foreach (var response in responses)
        {
            using (response)
            {
                using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
                AssertShape(doc.RootElement, Schema("Problem"), $"{(int)response.StatusCode} body");
                Assert.False(doc.RootElement.TryGetProperty("errors", out _));
            }
        }
    }

    // The contract documents POST 400 as ValidationProblem (errors is required). A malformed JSON
    // body gets a plain Problem without "errors" (see CustomerEndpoints.Malformed). The test pins the
    // current behavior to the base Problem schema; the difference is reported in the task 9.3 report.
    [Fact]
    public async Task Malformed_json_400_matches_the_Problem_base_schema_only()
    {
        using var response = await PostRaw("{\"name\": ", "application/json");
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        AssertShape(doc.RootElement, Schema("Problem"), "malformed 400 body");
        Assert.False(doc.RootElement.TryGetProperty("errors", out _));
    }

    // ---------- Error codes ----------

    [Fact]
    public async Task Every_error_code_in_a_400_is_listed_in_x_error_codes()
    {
        var listed = ((YamlSequenceNode)_contract.Children[new YamlScalarNode("x-error-codes")]).Children
            .Select(c => ((YamlScalarNode)c).Value!).ToHashSet();

        var multi = ValidJson();
        multi["email"] = "not-an-email";
        multi["address"]!["zip"] = "1234";
        multi["governmentId"]!["issuingAuthority"] = "ZZ";
        multi["ssn"] = "000-00-0000";
        multi["creditInquiryConsent"] = false;

        var badDate = ValidJson();
        badDate["dateOfBirth"] = "1988-02-30";
        var badEnum = ValidJson();
        badEnum["housing"]!["status"] = "rent";
        var badMoney = ValidJson();
        badMoney["grossAnnualIncome"] = "115000";
        var missing = ValidJson();
        missing.Remove("name");

        var seen = new HashSet<string>();
        foreach (var body in new[] { multi, badDate, badEnum, badMoney, missing })
        {
            using var response = await Post(body);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            foreach (var error in doc.RootElement.GetProperty("errors").EnumerateArray())
            {
                seen.Add(error.GetProperty("code").GetString()!);
            }
        }

        Assert.True(seen.Count >= 6, "The scenarios should produce several different codes.");
        var unlisted = seen.Except(listed).ToList();
        Assert.True(unlisted.Count == 0, "Codes in a 400 but not in x-error-codes: " + string.Join(", ", unlisted));
    }

    // ---------- Request property names ----------

    [Fact]
    public void Request_schema_property_names_equal_the_request_record_json_names()
    {
        var differences = new List<string>();
        CompareRequestType(typeof(CreateCustomerRequest), Schema("CreateCustomerRequest"), "CreateCustomerRequest", differences);
        Assert.True(differences.Count == 0, string.Join(Environment.NewLine, differences));
    }

    private void CompareRequestType(Type type, YamlNode schema, string path, List<string> differences)
    {
        var contract = Flatten(schema);
        var code = ApiOptions.GetTypeInfo(type).Properties.Select(p => p.Name).ToHashSet();

        foreach (var name in contract.Properties.Keys.Except(code))
            differences.Add($"{path}.{name}: in openapi.yaml, not in the C# record");
        foreach (var name in code.Except(contract.Properties.Keys))
            differences.Add($"{path}.{name}: in the C# record, not in openapi.yaml");

        foreach (var property in ApiOptions.GetTypeInfo(type).Properties)
        {
            var propertyType = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
            var isRecord = propertyType.Assembly == typeof(CreateCustomerRequest).Assembly && !propertyType.IsEnum;
            if (isRecord && contract.Properties.TryGetValue(property.Name, out var child))
            {
                CompareRequestType(propertyType, child, $"{path}.{property.Name}", differences);
            }
        }
    }

    // ---------- Schema helpers ----------

    private sealed record Flat(Dictionary<string, YamlNode> Properties, HashSet<string> Required, YamlNode? Items);

    private YamlNode Schema(string name) => Resolve($"#/components/schemas/{name}");

    private YamlNode Resolve(string reference)
    {
        YamlNode node = _contract;
        foreach (var segment in reference.TrimStart('#', '/').Split('/'))
        {
            node = ((YamlMappingNode)node).Children[new YamlScalarNode(segment)];
        }
        return node;
    }

    private YamlNode Deref(YamlNode node) =>
        node is YamlMappingNode map && map.Children.TryGetValue(new YamlScalarNode("$ref"), out var r)
            ? Deref(Resolve(((YamlScalarNode)r).Value!))
            : node;

    // Merges properties, required, and items through $ref and allOf.
    private Flat Flatten(YamlNode schema)
    {
        var flat = new Flat([], [], null);
        if (Deref(schema) is not YamlMappingNode map) return flat;

        foreach (var (key, value) in map.Children)
        {
            switch (((YamlScalarNode)key).Value)
            {
                case "properties":
                    foreach (var (n, v) in ((YamlMappingNode)value).Children) flat.Properties[((YamlScalarNode)n).Value!] = v;
                    break;
                case "required":
                    foreach (var r in ((YamlSequenceNode)value).Children) flat.Required.Add(((YamlScalarNode)r).Value!);
                    break;
                case "allOf":
                    foreach (var part in ((YamlSequenceNode)value).Children)
                    {
                        var sub = Flatten(part);
                        foreach (var (n, v) in sub.Properties) flat.Properties[n] = v;
                        flat.Required.UnionWith(sub.Required);
                        flat = flat with { Items = sub.Items ?? flat.Items };
                    }
                    break;
                case "items":
                    flat = flat with { Items = value };
                    break;
            }
        }
        return flat;
    }

    // Required properties are present, no property outside the schema, recursively.
    private void AssertShape(JsonElement element, YamlNode schema, string path)
    {
        var flat = Flatten(schema);

        if (element.ValueKind == JsonValueKind.Array && flat.Items is not null)
        {
            var index = 0;
            foreach (var item in element.EnumerateArray()) AssertShape(item, flat.Items, $"{path}[{index++}]");
            return;
        }

        if (element.ValueKind != JsonValueKind.Object || flat.Properties.Count == 0) return;

        var actual = element.EnumerateObject().Select(p => p.Name).ToHashSet();
        var missing = flat.Required.Except(actual).ToList();
        var extra = actual.Except(flat.Properties.Keys).ToList();
        Assert.True(missing.Count == 0, $"{path}: required in contract, absent in response: {string.Join(", ", missing)}");
        Assert.True(extra.Count == 0, $"{path}: in response, not in contract: {string.Join(", ", extra)}");

        foreach (var property in element.EnumerateObject())
        {
            AssertShape(property.Value, flat.Properties[property.Name], $"{path}.{property.Name}");
        }
    }

    // ---------- Contract readers ----------

    private IEnumerable<(string Method, string Path)> ContractOperations()
    {
        var paths = (YamlMappingNode)_contract.Children[new YamlScalarNode("paths")];
        foreach (var (pathKey, pathValue) in paths.Children)
        {
            foreach (var (methodKey, _) in ((YamlMappingNode)pathValue).Children)
            {
                var method = ((YamlScalarNode)methodKey).Value!;
                if (HttpMethodKeys.Contains(method)) yield return (method, ((YamlScalarNode)pathKey).Value!);
            }
        }
    }

    private IEnumerable<(int Status, string[] ContentTypes)> DocumentedResponses(string method, string path)
    {
        var operation = (YamlMappingNode)((YamlMappingNode)((YamlMappingNode)
            ((YamlMappingNode)_contract.Children[new YamlScalarNode("paths")]).Children[new YamlScalarNode(path)])
            .Children[new YamlScalarNode(method)]);
        var responses = (YamlMappingNode)operation.Children[new YamlScalarNode("responses")];

        foreach (var (statusKey, value) in responses.Children)
        {
            var response = (YamlMappingNode)Deref(value);
            var contentTypes = response.Children.TryGetValue(new YamlScalarNode("content"), out var content)
                ? ((YamlMappingNode)content).Children.Keys.Select(k => ((YamlScalarNode)k).Value!).ToArray()
                : [];
            yield return (int.Parse(((YamlScalarNode)statusKey).Value!), contentTypes);
        }
    }

    // ---------- HTTP helpers ----------

    private static JsonObject ValidJson() =>
        JsonNode.Parse(JsonSerializer.Serialize(RequestBuilder.Valid(), ApiOptions))!.AsObject();

    private static JsonObject WithEmail(JsonObject json, string email)
    {
        json["email"] = email;
        return json;
    }

    private static JsonObject Padded(JsonObject json)
    {
        json["padding"] = new string('a', 33 * 1024);
        return json;
    }

    private Task<HttpResponseMessage> Post(JsonObject json) => PostRaw(json.ToJsonString(), "application/json");

    private async Task<HttpResponseMessage> PostRaw(string text, string mediaType)
    {
        using var client = _factory.CreateClient();
        return await client.PostAsync(CustomersUrl, new StringContent(text, Encoding.UTF8, mediaType));
    }

    private async Task<HttpResponseMessage> Get(string id)
    {
        using var client = _factory.CreateClient();
        return await client.GetAsync($"{CustomersUrl}/{Uri.EscapeDataString(id)}");
    }

    private static CustomerResponse Sample(Guid id) => new(
        id,
        new DateTimeOffset(2025, 6, 15, 0, 0, 0, TimeSpan.Zero),
        new PersonName("Michael", "Robert", "Davis", null),
        new DateOnly(1988, 5, 22),
        "4321",
        "michael.davis@example.com",
        "+15125550198",
        new AddressRequest("412 W 4th St", "Apt 12", "Austin", "TX", "78701", new DateOnly(2022, 1, 1)),
        new HousingRequest(HousingStatus.RENT, 1850m),
        new EmploymentRequest(EmploymentStatus.EMPLOYED_FULL_TIME, "Example Corp", "Analyst", new DateOnly(2021, 1, 1)),
        115000m,
        new GovernmentIdResponse(GovernmentIdType.DRIVERS_LICENSE, "TX", new DateOnly(2029, 5, 31)));

    private sealed class StubService : ICustomerRegistrationService
    {
        public static readonly Guid CustomerId = Guid.Parse("11111111-2222-3333-4444-555555555555");
        public RegistrationResult? Result { get; set; }
        public bool Throw { get; set; }

        public Task<RegistrationResult> RegisterAsync(
            CreateCustomerRequest normalizedRequest, ConnectionInfo connection, CancellationToken cancellationToken)
        {
            if (Throw) throw new InvalidOperationException("drift-test-secret");
            return Task.FromResult(Result ?? new RegistrationResult.Created(Sample(CustomerId)));
        }
    }

    private sealed class StubReader : ICustomerReader
    {
        public bool Throw { get; set; }

        public Task<CustomerResponse?> FindAsync(Guid id, CancellationToken cancellationToken)
        {
            if (Throw) throw new InvalidOperationException("drift-test-secret");
            return Task.FromResult<CustomerResponse?>(id == KnownId ? Sample(KnownId) : null);
        }
    }
}
