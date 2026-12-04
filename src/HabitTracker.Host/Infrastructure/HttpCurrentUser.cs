using System.Security.Claims;
using HabitTracker.Application.Interfaces;
using HabitTracker.Domain;
using HabitTracker.Infrastructure.Authentication;

namespace HabitTracker.Host.Infrastructure;

/// <summary>
/// Reads the current user from the claims of the validated JWT (HttpContext.User).
/// Replaces the Lab 1 DemoCurrentUser.
/// </summary>
public sealed class HttpCurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public HttpCurrentUser(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private ClaimsPrincipal Principal =>
        _httpContextAccessor.HttpContext?.User
        ?? throw new InvalidOperationException("There is no HTTP request.");

    public int UserId => int.Parse(GetRequiredClaim(JwtClaimNames.Subject));

    public UserRole Role => Enum.Parse<UserRole>(GetRequiredClaim(JwtClaimNames.Role));

    public Guid SessionId => Guid.Parse(GetRequiredClaim(JwtClaimNames.SessionId));

    private string GetRequiredClaim(string type)
    {
        // Every endpoint (except [AllowAnonymous]) requires a valid token, so the claim is always there.
        return Principal.FindFirstValue(type)
            ?? throw new InvalidOperationException($"Claim '{type}' is missing. Is the endpoint [AllowAnonymous]?");
    }
}
