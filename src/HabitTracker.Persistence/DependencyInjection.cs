using HabitTracker.Application.Interfaces;
using HabitTracker.Persistence.Data;
using HabitTracker.Persistence.Repositories;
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
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        return services;
    }
}
