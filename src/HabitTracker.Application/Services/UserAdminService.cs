using HabitTracker.Application.Exceptions;
using HabitTracker.Application.Interfaces;
using HabitTracker.Application.Models;
using HabitTracker.Application.Models.Users;
using HabitTracker.Domain;

namespace HabitTracker.Application.Services;

/// <summary>User management. Only reachable through endpoints with the "AdminOnly" policy.</summary>
public sealed class UserAdminService
{
    private readonly IUserRepository _userRepository;
    private readonly IUserSessionRepository _sessionRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly TimeProvider _timeProvider;

    public UserAdminService(
        IUserRepository userRepository,
        IUserSessionRepository sessionRepository,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser,
        TimeProvider timeProvider)
    {
        _userRepository = userRepository;
        _sessionRepository = sessionRepository;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _timeProvider = timeProvider;
    }

    public async Task<PagedResponse<UserResponse>> GetAllAsync(UserQuery query, CancellationToken cancellationToken)
    {
        var (users, totalCount) = await _userRepository.GetPageAsync(
            query.Search, query.Role, query.Page, query.PageSize, cancellationToken);

        return new PagedResponse<UserResponse>
        {
            Items = users.Select(UserResponse.From).ToList(),
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<UserResponse?> GetByIdAsync(int userId, CancellationToken cancellationToken)
    {
        User? user = await _userRepository.GetByIdAsync(userId, cancellationToken);
        return user is null ? null : UserResponse.From(user);
    }

    public async Task<UserResponse?> ChangeRoleAsync(int userId, UserRole role, CancellationToken cancellationToken)
    {
        if (userId == _currentUser.UserId)
        {
            // Protects against the system being left without an admin by mistake.
            throw new ForbiddenException("You cannot change your own role.");
        }

        User? user = await _userRepository.GetByIdAsync(userId, cancellationToken);
        if (user is null)
        {
            return null;
        }

        if (user.Role != role)
        {
            user.ChangeRole(role);

            // Existing tokens still contain the old role, so the user's sessions are closed
            // and the new role takes effect on the next login.
            await RevokeAllSessionsAsync(user.Id, "Role changed", cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return UserResponse.From(user);
    }

    public async Task<bool> DeleteAsync(int userId, CancellationToken cancellationToken)
    {
        if (userId == _currentUser.UserId)
        {
            throw new ForbiddenException("You cannot delete your own account here.");
        }

        User? user = await _userRepository.GetByIdAsync(userId, cancellationToken);
        if (user is null)
        {
            return false;
        }

        _userRepository.Remove(user);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }

    private async Task RevokeAllSessionsAsync(int userId, string reason, CancellationToken cancellationToken)
    {
        DateTime now = _timeProvider.GetUtcNow().UtcDateTime;
        IReadOnlyList<UserSession> sessions = await _sessionRepository.GetActiveByUserIdAsync(userId, now, cancellationToken);

        foreach (UserSession session in sessions)
        {
            session.Revoke(now, reason);
        }
    }
}
