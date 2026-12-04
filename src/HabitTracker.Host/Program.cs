using HabitTracker.Application;
using HabitTracker.Application.Interfaces;
using HabitTracker.Host.Infrastructure;
using HabitTracker.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

// Every error is returned as ProblemDetails JSON (RFC 9457).
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Connection string 'Default' not found.");

builder.Services.AddPersistence(connectionString);
builder.Services.AddApplication();

// Lab 1: no login yet, every request is made as the demo user.
builder.Services.AddSingleton<DemoCurrentUser>();
builder.Services.AddSingleton<ICurrentUser>(services => services.GetRequiredService<DemoCurrentUser>());

builder.Services.AddControllers();

var app = builder.Build();

app.UseExceptionHandler();
// Empty error responses (e.g. 404 for an unknown route, 405) also get a ProblemDetails body.
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
        options.SwaggerEndpoint("/openapi/v1.json", "HabitTracker API"));
}

app.UseHttpsRedirection();
app.MapControllers();

// Apply migrations, seed demo data and remember the demo user's id.
int demoUserId = await app.Services.InitializeDatabaseAsync();
app.Services.GetRequiredService<DemoCurrentUser>().UserId = demoUserId;

app.Run();
