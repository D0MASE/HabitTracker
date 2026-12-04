using HabitTracker.Application.Exceptions;
using HabitTracker.Application.Interfaces;
using HabitTracker.Application.Models.Auth;
using HabitTracker.Application.Models.Users;
using HabitTracker.Domain;

namespace HabitTracker.Application.Services;

/// <summary>
/// Register, login, refresh token rotation and logout.
///
/// Token strategy:
///  - access token: JWT, lives 15 min, sent in the "Authorization: Bearer" header;
///  - refresh token: random string, lives 7 days (sliding), sent only in an HttpOnly cookie;
///  - every login creates a UserSession row; logout / reuse detection revokes it,
///    and a revoked session also makes its not-yet-expired access tokens invalid.
/// </summary>
public sealed class AuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IUserSessionRepository _sessionRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenService _tokenService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public AuthService(
        IUserRepository userRepository,
        IUserSessionRepository sessionRepository,
        IPasswordHasher passwordHasher,
        ITokenService tokenService,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider)
    {
        _userRepository = userRepository;
        _sessionRepository = sessionRepository;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    private DateTime Now => _timeProvider.GetUtcNow().UtcDateTime;

    public async Task<UserResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        if (await _userRepository.EmailExistsAsync(request.Email, cancellationToken))
        {
            throw new ConflictException("A user with this email already exists.");
        }

        // The password itself is never stored, only a salted PBKDF2 hash.
        User user = new User(request.Email, _passwordHasher.Hash(request.Password), request.NickName);

        await _userRepository.AddAsync(user, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return UserResponse.From(user);
    }

    /// <summary>Returns null when the email or password is wrong (the API answers 401).</summary>
    public async Task<AuthResult?> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        User? user = await _userRepository.GetByEmailAsync(request.Email, cancellationToken);

        if (user is null)
        {
            // Hash anyway, so "no such email" takes as long as "wrong password"
            // and the response time does not reveal which emails are registered.
            _passwordHasher.Hash(request.Password);
            return null;
        }

        if (!_passwordHasher.Verify(user.PasswordHash, request.Password))
        {
            return null;
        }

        string refreshToken = _tokenService.GenerateRefreshToken();
        UserSession session = new UserSession(
            user.Id,
            _tokenService.HashRefreshToken(refreshToken),
            Now,
            Now + _tokenService.RefreshTokenLifetime);

        await _sessionRepository.AddAsync(session, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return CreateResult(user, session, refreshToken);
    }

    /// <summary>
    /// Exchanges a valid refresh token for a new access token AND a new refresh token (rotation).
    /// Returns null (401) for unknown, expired, revoked or already used tokens.
    /// </summary>
    public async Task<AuthResult?> RefreshAsync(string? refreshToken, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return null;
        }

        string hash = _tokenService.HashRefreshToken(refreshToken);
        UserSession? session = await _sessionRepository.GetByRefreshTokenHashAsync(hash, cancellationToken);

        if (session is null || !session.IsActive(Now))
        {
            return null;
        }

        if (session.RefreshTokenHash != hash)
        {
            // An old (already rotated) token was used again. Either the real user or an attacker
            // has a copy -> we cannot tell who, so the whole session is closed. Both must log in again.
            session.Revoke(Now, "Refresh token reuse detected");
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return null;
        }

        string newRefreshToken = _tokenService.GenerateRefreshToken();
        session.Rotate(_tokenService.HashRefreshToken(newRefreshToken), Now, Now + _tokenService.RefreshTokenLifetime);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // The user is loaded from the database, so a changed role or nickname appears in the new token.
        return CreateResult(session.User, session, newRefreshToken);
    }

    public async Task LogoutAsync(Guid sessionId, CancellationToken cancellationToken)
    {
        UserSession? session = await _sessionRepository.GetByIdAsync(sessionId, cancellationToken);
        if (session is null)
        {
            return;
        }

        session.Revoke(Now, "Logout");
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Called for every request with a JWT: is the token's session still open?</summary>
    public Task<bool> IsSessionActiveAsync(Guid sessionId, int userId, CancellationToken cancellationToken)
    {
        return _sessionRepository.IsActiveAsync(sessionId, userId, Now, cancellationToken);
    }

    public async Task<UserResponse?> GetUserAsync(int userId, CancellationToken cancellationToken)
    {
        User? user = await _userRepository.GetByIdAsync(userId, cancellationToken);
        return user is null ? null : UserResponse.From(user);
    }

    private AuthResult CreateResult(User user, UserSession session, string refreshToken)
    {
        AccessToken accessToken = _tokenService.CreateAccessToken(user, session.Id, Now);

        AuthResponse response = new AuthResponse
        {
            AccessToken = accessToken.Token,
            ExpiresAt = accessToken.ExpiresAt,
            User = UserResponse.From(user)
        };

        return new AuthResult(response, refreshToken, session.ExpiresAt);
    }
}
