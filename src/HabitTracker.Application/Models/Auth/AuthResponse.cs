using HabitTracker.Application.Models.Users;

namespace HabitTracker.Application.Models.Auth;

/// <summary>
/// Body of a successful login / refresh. The refresh token is NOT here:
/// it is sent only as an HttpOnly cookie, so JavaScript cannot read (steal) it.
/// </summary>
public sealed class AuthResponse
{
    public required string AccessToken { get; init; }
    public string TokenType { get; init; } = "Bearer";
    public required DateTime ExpiresAt { get; init; }
    public required UserResponse User { get; init; }
}
