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
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        return services;
    }

    /// <summary>
    /// Applies pending migrations and fills the database with demo data.
    /// Returns the demo user's id (used instead of a logged-in user in Lab 1).
    /// </summary>
    public static async Task<int> InitializeDatabaseAsync(
        this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        using IServiceScope scope = services.CreateScope();
        HabitTrackerDbContext dbContext = scope.ServiceProvider.GetRequiredService<HabitTrackerDbContext>();

        await dbContext.Database.MigrateAsync(cancellationToken);
        return await DatabaseSeeder.SeedAsync(dbContext, cancellationToken);
    }
}
