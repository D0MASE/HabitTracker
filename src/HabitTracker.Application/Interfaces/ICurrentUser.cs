using HabitTracker.Domain;

namespace HabitTracker.Application.Interfaces;

/// <summary>
/// The logged-in user of the current request. The values come from the validated JWT,
/// never from the request body or URL, so a client cannot pretend to be someone else.
/// </summary>
public interface ICurrentUser
{
    int UserId { get; }

    UserRole Role { get; }

    Guid SessionId { get; }
}
