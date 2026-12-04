namespace HabitTracker.Infrastructure.Authentication;

/// <summary>Claim names written into the access token (short standard JWT names).</summary>
public static class JwtClaimNames
{
    public const string Subject = "sub";      // user id
    public const string Email = "email";
    public const string Name = "name";        // nickname
    public const string Role = "role";        // User / Moderator / Admin
    public const string SessionId = "sid";    // UserSession.Id, used for logout / revocation
    public const string TokenId = "jti";      // unique id of this token
}
