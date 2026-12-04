namespace HabitTracker.Domain;

/// <summary>
/// One login of a user (one device / browser). The server keeps it so that tokens
/// can be revoked: the JWT carries the session id ("sid" claim) and every request
/// checks that the session is still active.
/// Only a SHA-256 hash of the refresh token is stored, never the token itself.
/// </summary>
public class UserSession
{
    public Guid Id { get; private set; }

    public int UserId { get; private set; }
    public User User { get; private set; } = null!;

    public string RefreshTokenHash { get; private set; }

    // The token that was replaced by the last rotation. If someone presents it again,
    // the token was stolen (or copied) -> the whole session is revoked.
    public string? PreviousRefreshTokenHash { get; private set; }

    public DateTime CreatedAt { get; private set; }
    public DateTime LastRefreshedAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }

    public DateTime? RevokedAt { get; private set; }
    public string? RevokedReason { get; private set; }

    public UserSession(int userId, string refreshTokenHash, DateTime now, DateTime expiresAt)
    {
        if (userId <= 0)
        {
            throw new DomainException("User id must be positive.");
        }

        Id = Guid.CreateVersion7();
        UserId = userId;
        RefreshTokenHash = CheckHash(refreshTokenHash);
        CreatedAt = now;
        LastRefreshedAt = now;
        ExpiresAt = expiresAt;
    }

    // Used by EF Core when reading from the database.
    private UserSession()
    {
        RefreshTokenHash = null!;
    }

    public bool IsActive(DateTime now)
    {
        return RevokedAt is null && ExpiresAt > now;
    }

    /// <summary>
    /// Refresh token rotation: the old token stops working and a new one is issued.
    /// The expiry slides forward, so an active user never has to log in again.
    /// </summary>
    public void Rotate(string newRefreshTokenHash, DateTime now, DateTime expiresAt)
    {
        if (!IsActive(now))
        {
            throw new DomainException("Session is not active.");
        }

        PreviousRefreshTokenHash = RefreshTokenHash;
        RefreshTokenHash = CheckHash(newRefreshTokenHash);
        LastRefreshedAt = now;
        ExpiresAt = expiresAt;
    }

    public void Revoke(DateTime now, string reason)
    {
        if (RevokedAt is not null)
        {
            return;
        }

        RevokedAt = now;
        RevokedReason = reason;
    }

    private static string CheckHash(string hash)
    {
        if (string.IsNullOrWhiteSpace(hash))
        {
            throw new DomainException("Refresh token hash cannot be empty.");
        }

        return hash;
    }
}
