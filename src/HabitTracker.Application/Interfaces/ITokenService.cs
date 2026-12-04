using HabitTracker.Domain;

namespace HabitTracker.Application.Interfaces;

public interface ITokenService
{
    TimeSpan RefreshTokenLifetime { get; }

    /// <summary>Short-lived signed JWT with the user's id, role and session id.</summary>
    AccessToken CreateAccessToken(User user, Guid sessionId, DateTime now);

    /// <summary>Long random opaque string (not a JWT). Only its hash is stored.</summary>
    string GenerateRefreshToken();

    string HashRefreshToken(string refreshToken);
}

public sealed record AccessToken(string Token, DateTime ExpiresAt);
