namespace HabitTracker.Host.Authorization;

/// <summary>Names of the authorization policies used in [Authorize(Policy = ...)].</summary>
public static class Policies
{
    public const string AdminOnly = "AdminOnly";
    public const string ModeratorOrAdmin = "ModeratorOrAdmin";
}
