using HabitTracker.Application.Interfaces;
using HabitTracker.Application.Models.Auth;
using HabitTracker.Application.Models.Users;
using HabitTracker.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using HabitTracker.Host.Authorization;
using Microsoft.AspNetCore.RateLimiting;

namespace HabitTracker.Host.Controllers;

[Route("api/auth")]
public sealed class AuthController : ApiControllerBase
{
    // The refresh token cookie is sent by the browser only to /api/auth/* (not to every API call).
    private const string RefreshCookieName = "refreshToken";
    private const string RefreshCookiePath = "/api/auth";

    private readonly AuthService _authService;
    private readonly ICurrentUser _currentUser;
    private readonly IWebHostEnvironment _environment;
    private readonly SameSiteMode _cookieSameSite;

    public AuthController(
        AuthService authService, ICurrentUser currentUser, IWebHostEnvironment environment, IConfiguration configuration)
    {
        _authService = authService;
        _currentUser = currentUser;
        _environment = environment;
        // Strict by default (the React app is served from the same site as the API).
        // "None" would be needed only if the client called the API from another domain.
        _cookieSameSite = configuration.GetValue("Auth:RefreshCookieSameSite", SameSiteMode.Strict);
    }

    [HttpPost("register")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserResponse>> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        UserResponse user = await _authService.RegisterAsync(request, cancellationToken);

        user.Links.Add(Link(nameof(Login), null, "login", "POST"));
        return CreatedAtAction(nameof(Me), null, user);
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        AuthResult? result = await _authService.LoginAsync(request, cancellationToken);
        if (result is null)
        {
            // The same message for "no such email" and "wrong password" - does not reveal which emails exist.
            return Problem(statusCode: StatusCodes.Status401Unauthorized,
                title: "Unauthorized", detail: "Invalid email or password.");
        }

        SetRefreshCookie(result);
        return Ok(result.Response);
    }

    /// <summary>
    /// Takes the refresh token from the HttpOnly cookie and returns a new access token.
    /// The cookie is replaced with a new refresh token (rotation).
    /// </summary>
    [HttpPost("refresh")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthResponse>> Refresh(CancellationToken cancellationToken)
    {
        string? refreshToken = Request.Cookies[RefreshCookieName];

        AuthResult? result = await _authService.RefreshAsync(refreshToken, cancellationToken);
        if (result is null)
        {
            DeleteRefreshCookie();
            return Problem(statusCode: StatusCodes.Status401Unauthorized,
                title: "Unauthorized", detail: "Refresh token is missing, expired or revoked. Please log in again.");
        }

        SetRefreshCookie(result);
        return Ok(result.Response);
    }

    /// <summary>Closes the current session: its refresh token AND access tokens stop working.</summary>
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        await _authService.LogoutAsync(_currentUser.SessionId, cancellationToken);

        DeleteRefreshCookie();
        return NoContent();
    }

    [HttpGet("me")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UserResponse>> Me(CancellationToken cancellationToken)
    {
        UserResponse? user = await _authService.GetUserAsync(_currentUser.UserId, cancellationToken);
        if (user is null)
        {
            return NotFound();
        }

        user.Links.Add(Link(nameof(Me), null, "self", "GET"));
        user.Links.Add(Link(nameof(Refresh), null, "refresh", "POST"));
        user.Links.Add(Link(nameof(Logout), null, "logout", "POST"));
        user.Links.Add(Link(nameof(GoalsController.GetAll), null, "goals", "GET", "Goals"));
        return Ok(user);
    }

    private void SetRefreshCookie(AuthResult result)
    {
        Response.Cookies.Append(RefreshCookieName, result.RefreshToken, CreateCookieOptions(result.RefreshTokenExpiresAt));
    }

    private void DeleteRefreshCookie()
    {
        Response.Cookies.Delete(RefreshCookieName, CreateCookieOptions(expires: null));
    }

    private CookieOptions CreateCookieOptions(DateTime? expires)
    {
        return new CookieOptions
        {
            // JavaScript cannot read the cookie -> an XSS attack cannot steal the refresh token.
            HttpOnly = true,
            // Sent only over HTTPS. Locally over plain http (Postman, localhost) it is allowed in Development.
            Secure = !_environment.IsDevelopment() || Request.IsHttps,
            // Not sent with requests started from other sites -> protects /refresh from CSRF.
            SameSite = _cookieSameSite,
            Path = RefreshCookiePath,
            Expires = expires
        };
    }
}
