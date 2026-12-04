namespace HabitTracker.Application.Interfaces;

/// <summary>
/// Who is making the request. Lab 1 uses a demo user;
/// Lab 2 will read the id from the JWT token instead.
/// </summary>
public interface ICurrentUser
{
    int UserId { get; }
}
