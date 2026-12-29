const long MaxRequestBodyBytes = 32 * 1024;

var builder = WebApplication.CreateBuilder(args);

// --- Host hardening (task 2.2) ---
builder.WebHost.ConfigureKestrel(options =>
{
    options.AddServerHeader = false;
    options.Limits.MaxRequestBodySize = MaxRequestBodyBytes;
});

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        // An empty list allows no origin at all.
        policy.WithOrigins(allowedOrigins)
            .WithMethods("GET", "POST")
            .WithHeaders("Content-Type");
    });
});

// --- Error handling (task 2.3) ---
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<CustomerRegistration.Api.Errors.ProblemDetailsExceptionHandler>();

// --- Crypto keys (task 3.1): startup fails on missing, weak, or equal keys ---
CustomerRegistration.Api.Security.CryptoOptionsExtensions.AddCryptoOptions(builder.Services);

// --- Data (task 7.3): lazy connection string, no connection at startup ---
CustomerRegistration.Api.Data.CustomerDataExtensions.AddCustomerData(builder.Services, builder.Configuration);

// --- Customer registration endpoint (task 8.1 part A) ---
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<CustomerRegistration.Api.Customers.Validation.CustomerRequestValidator>();
// --- End customer registration endpoint ---

// --- Customer registration persistence (task 8.1 part B) ---
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<CustomerRegistration.Api.Security.ISsnHasher, CustomerRegistration.Api.Security.SsnHasher>();
builder.Services.AddSingleton<CustomerRegistration.Api.Security.ISensitiveDataProtector, CustomerRegistration.Api.Security.SensitiveDataProtector>();
builder.Services.AddScoped<CustomerRegistration.Api.Customers.ICustomerRegistrationService, CustomerRegistration.Api.Customers.CustomerRegistrationService>();
// --- End customer registration persistence ---

// --- Customer read (task 8.2) ---
builder.Services.AddScoped<CustomerRegistration.Api.Customers.ICustomerReader, CustomerRegistration.Api.Customers.CustomerReader>();
// --- End customer read ---

var app = builder.Build();

// First in the pipeline so it also covers later middleware, in every environment.
app.UseExceptionHandler();

app.Use(async (context, next) =>
{
    context.Response.OnStarting(() =>
    {
        var headers = context.Response.Headers;
        headers.CacheControl = "no-store";
        headers.XContentTypeOptions = "nosniff";
        headers["Referrer-Policy"] = "no-referrer";
        return Task.CompletedTask;
    });
    await next();
});

app.UseCors();
// --- End host hardening ---

CustomerRegistration.Api.Customers.CustomerEndpoints.MapCustomerEndpoints(app);

app.Run();

// Makes the entry point visible to WebApplicationFactory in integration tests.
public partial class Program;
