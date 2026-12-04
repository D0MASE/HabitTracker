using System.Text.Json.Serialization;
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

builder.Services.AddPersistence(connectionString);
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

var app = builder.Build();

app.UseExceptionHandler();
// Empty error responses (401, 403, 404 for an unknown route, 405, 429) also get a ProblemDetails body.
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
    app.UseSwaggerUI(options =>
        options.SwaggerEndpoint("/openapi/v1.json", "HabitTracker API"));
}

app.UseHttpsRedirection();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapControllers();

// Test accounts are created only when a password is configured (Seed:Password / env Seed__Password).
// In Development a known default is used, so the app works right after cloning.
string? seedPassword = builder.Configuration["Seed:Password"];
if (string.IsNullOrWhiteSpace(seedPassword) && app.Environment.IsDevelopment())
{
    seedPassword = "Demo123!";
}

await app.Services.InitializeDatabaseAsync(seedPassword);

app.Run();
