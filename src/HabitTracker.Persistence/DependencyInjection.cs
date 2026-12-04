using HabitTracker.Application.Interfaces;
using HabitTracker.Persistence.Data;
using HabitTracker.Persistence.Repositories;
using HabitTracker.Persistence.Seeding;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HabitTracker.Persistence;

public static class DependencyInjection
{
    public static IServiceCollection AddPersistence(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<HabitTrackerDbContext>(
            options => options.UseNpgsql(connectionString)
        );

        services.AddScoped<IGoalRepository, GoalRepository>();
        services.AddScoped<IHabitRepository, HabitRepository>();
        services.AddScoped<IHabitCompletionRepository, HabitCompletionRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IUserSessionRepository, UserSessionRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        return services;
    }

    /// <summary>
    /// Applies pending migrations. When a seed password is given, also creates the test accounts
    /// (demo, jonas, moderatorius, admin @habittracker.lt) and demo data.
    /// </summary>
    public static async Task InitializeDatabaseAsync(
        this IServiceProvider services, string? seedPassword, CancellationToken cancellationToken = default)
    {
        using IServiceScope scope = services.CreateScope();
        HabitTrackerDbContext dbContext = scope.ServiceProvider.GetRequiredService<HabitTrackerDbContext>();

        await dbContext.Database.MigrateAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(seedPassword))
        {
            IPasswordHasher passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
            await DatabaseSeeder.SeedAsync(dbContext, passwordHasher, seedPassword, cancellationToken);
        }
    }
}
