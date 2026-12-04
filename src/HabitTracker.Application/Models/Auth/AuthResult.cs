namespace HabitTracker.Application.Models.Auth;

/// <summary>What the service gives the controller: the response body plus the refresh token for the cookie.</summary>
public sealed record AuthResult(AuthResponse Response, string RefreshToken, DateTime RefreshTokenExpiresAt);
