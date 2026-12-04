using HabitTracker.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace HabitTracker.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<GoalService>();
        services.AddScoped<HabitService>();
        services.AddScoped<HabitCompletionService>();
        services.AddScoped<DashboardService>();

        return services;
    }
}
