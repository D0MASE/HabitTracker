using HabitTracker.Application.Interfaces;
using HabitTracker.Domain;
using Microsoft.AspNetCore.Identity;

namespace HabitTracker.Infrastructure.Authentication;

/// <summary>
/// Uses ASP.NET Core Identity's hasher: PBKDF2 with HMAC-SHA512, 100 000 iterations
/// and a random 128-bit salt per password (all stored inside the hash string).
/// </summary>
public sealed class PasswordHasher : IPasswordHasher
{
    private readonly PasswordHasher<User> _hasher = new();

    public string Hash(string password)
    {
        return _hasher.HashPassword(null!, password);
    }

    public bool Verify(string passwordHash, string password)
    {
        try
        {
            PasswordVerificationResult result = _hasher.VerifyHashedPassword(null!, passwordHash, password);
            return result != PasswordVerificationResult.Failed;
        }
        catch (FormatException)
        {
            // Not a valid hash (e.g. an old placeholder value) -> login is simply refused.
            return false;
        }
    }
}
