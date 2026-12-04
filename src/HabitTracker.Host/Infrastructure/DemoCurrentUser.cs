using HabitTracker.Application.Interfaces;

namespace HabitTracker.Host.Infrastructure;

/// <summary>
/// Lab 1 has no login yet, so every request is made as the seeded demo user.
/// The id is set once at startup (Program.cs). In Lab 2 this class is replaced
/// by an implementation that reads the user id from the JWT token.
/// </summary>
public sealed class DemoCurrentUser : ICurrentUser
{
    public int UserId { get; set; }
}
