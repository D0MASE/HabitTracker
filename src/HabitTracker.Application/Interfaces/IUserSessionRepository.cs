using HabitTracker.Domain;

namespace HabitTracker.Application.Interfaces;

public interface IUserSessionRepository
{
    Task<UserSession?> GetByIdAsync(Guid sessionId, CancellationToken cancellationToken);

    /// <summary>Finds the session whose current OR previous refresh token has this hash.</summary>
    Task<UserSession?> GetByRefreshTokenHashAsync(string refreshTokenHash, CancellationToken cancellationToken);

    Task<IReadOnlyList<UserSession>> GetActiveByUserIdAsync(int userId, DateTime now, CancellationToken cancellationToken);

    /// <summary>Fast check used on every authenticated request.</summary>
    Task<bool> IsActiveAsync(Guid sessionId, int userId, DateTime now, CancellationToken cancellationToken);

    Task AddAsync(UserSession session, CancellationToken cancellationToken);
}
