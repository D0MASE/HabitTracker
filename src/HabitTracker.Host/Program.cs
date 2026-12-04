using System.Text.Json.Serialization;
using Microsoft.AspNetCore.HttpOverrides;
using System.Threading.RateLimiting;
using HabitTracker.Application;
using HabitTracker.Application.Interfaces;
using HabitTracker.Host.Authorization;
using HabitTracker.Host.Infrastructure;
using HabitTracker.Infrastructure;
using HabitTracker.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi(options => options.AddDocumentTransformer<BearerSecuritySchemeTransformer>());

// Every error is returned as ProblemDetails JSON (RFC 9457).
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Connection string 'Default' not found.");

builder.Services.AddPersistence(ConnectionStringParser.Normalize(connectionString));
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// Lab 2: the current user comes from the JWT of the request.
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();

builder.Services.AddJwtAuthentication(builder.Environment.IsDevelopment());

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.AddPolicy(RateLimitPolicies.Auth, context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = builder.Configuration.GetValue("RateLimiting:AuthPermitLimit", 20),
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        }));
});

// The React client (Lab 3) runs on another port: it may call the API and send the refresh cookie.
string[] allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
    .WithOrigins(allowedOrigins)
    .AllowAnyHeader()
    .AllowAnyMethod()
    .AllowCredentials()));

builder.Services
    .AddControllers()
    // Roles are written as "Admin" instead of 3 in JSON; numbers are not accepted.
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(
        new JsonStringEnumConverter(allowIntegerValues: false)));

// In production the app runs behind a proxy (Render) that terminates HTTPS.
// The proxy tells the original scheme and client IP in X-Forwarded-* headers;
// without this Request.IsHttps would be false and the rate limiter would see only the proxy's IP.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

var app = builder.Build();

app.UseForwardedHeaders();

app.UseExceptionHandler();
// Empty error responses (401, 403, 404 for an unknown route, 405, 429) also get a ProblemDetails body.
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
    app.UseSwaggerUI(options =>
        options.SwaggerEndpoint("/openapi/v1.json", "HabitTracker API"));
}

// No HTTP -> HTTPS redirect: API clients (Postman, fetch) drop the Authorization header
// when following a redirect to another origin, so every call would end with 401.
// On the server HTTPS is enforced by the hosting proxy (Render); locally both
// http://localhost:5073 and https://localhost:7010 work directly.

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapControllers();

// Used by the hosting provider to check that the API is alive.
app.MapGet("/health", () => Results.Ok(new { status = "ok" })).AllowAnonymous();

// Test accounts are created only when a password is configured (Seed:Password / env Seed__Password).
// In Development a known default is used, so the app works right after cloning.
string? seedPassword = builder.Configuration["Seed:Password"];
if (string.IsNullOrWhiteSpace(seedPassword) && app.Environment.IsDevelopment())
{
    seedPassword = "Demo123!";
}

await app.Services.InitializeDatabaseAsync(seedPassword);

app.Run();
