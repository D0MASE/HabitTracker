namespace HabitTracker.Host.Authorization;

public static class RateLimitPolicies
{
    // Login, register and refresh: limited per IP address to slow down password guessing.
    public const string Auth = "auth";
}
