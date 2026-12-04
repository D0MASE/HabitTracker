namespace HabitTracker.Application.Exceptions;

/// <summary>
/// The user is logged in but is not allowed to do this action
/// (e.g. an admin trying to remove their own admin role). The API returns 403 Forbidden.
/// </summary>
public sealed class ForbiddenException : Exception
{
    public ForbiddenException(string message)
        : base(message)
    {
    }
}
