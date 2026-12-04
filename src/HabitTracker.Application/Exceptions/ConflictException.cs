namespace HabitTracker.Application.Exceptions;

/// <summary>
/// Thrown when a request clashes with existing data (e.g. a habit already
/// completed on that date). The API turns it into 409 Conflict.
/// </summary>
public sealed class ConflictException : Exception
{
    public ConflictException(string message)
        : base(message)
    {
    }
}
