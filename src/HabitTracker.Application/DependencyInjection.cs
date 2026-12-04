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
        services.AddScoped<AuthService>();
        services.AddScoped<UserAdminService>();
        services.AddScoped<ModerationService>();

        // Current time comes through TimeProvider, so token expiry logic can be tested with a fake clock.
        services.AddSingleton(TimeProvider.System);

        return services;
    }
}
