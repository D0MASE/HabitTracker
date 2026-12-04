namespace HabitTracker.Domain;

/// <summary>
/// Thrown when a domain rule is broken (e.g. empty name, negative reward).
/// The API turns it into 400 Bad Request.
/// </summary>
public sealed class DomainException : Exception
{
    public DomainException(string message)
        : base(message)
    {
    }
}
