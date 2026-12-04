using HabitTracker.Application.Interfaces;
using HabitTracker.Domain;
using HabitTracker.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace HabitTracker.Persistence.Repositories;

internal sealed class UserSessionRepository : IUserSessionRepository
{
    private readonly HabitTrackerDbContext _dbContext;

    public UserSessionRepository(HabitTrackerDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<UserSession?> GetByIdAsync(Guid sessionId, CancellationToken cancellationToken)
    {
        return await _dbContext.UserSessions.FirstOrDefaultAsync(session => session.Id == sessionId, cancellationToken);
    }

    public async Task<UserSession?> GetByRefreshTokenHashAsync(string refreshTokenHash, CancellationToken cancellationToken)
    {
        return await _dbContext.UserSessions
            .Include(session => session.User)
            .FirstOrDefaultAsync(session =>
                session.RefreshTokenHash == refreshTokenHash
                || session.PreviousRefreshTokenHash == refreshTokenHash,
                cancellationToken);
    }

    public async Task<IReadOnlyList<UserSession>> GetActiveByUserIdAsync(
        int userId, DateTime now, CancellationToken cancellationToken)
    {
        return await _dbContext.UserSessions
            .Where(session => session.UserId == userId && session.RevokedAt == null && session.ExpiresAt > now)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> IsActiveAsync(Guid sessionId, int userId, DateTime now, CancellationToken cancellationToken)
    {
        return await _dbContext.UserSessions.AnyAsync(session =>
            session.Id == sessionId
            && session.UserId == userId
            && session.RevokedAt == null
            && session.ExpiresAt > now,
            cancellationToken);
    }

    public async Task AddAsync(UserSession session, CancellationToken cancellationToken)
    {
        await _dbContext.UserSessions.AddAsync(session, cancellationToken);
    }
}
