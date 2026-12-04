namespace HabitTracker.Application.Interfaces;

public interface IPasswordHasher
{
    string Hash(string password);

    /// <summary>Returns false for a wrong password or a broken / unknown hash format.</summary>
    bool Verify(string passwordHash, string password);
}
