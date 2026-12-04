using HabitTracker.Application.Services;
using HabitTracker.Domain;
using HabitTracker.Infrastructure.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace HabitTracker.Host.Authorization;

public static class AuthenticationSetup
{
    public static IServiceCollection AddJwtAuthentication(this IServiceCollection services, bool isDevelopment)
    {
        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer();

        // Configured through options so that the validated JwtOptions (key from user-secrets / env) are used.
        services
            .AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((options, jwtOptions) =>
            {
                JwtOptions jwt = jwtOptions.Value;

                // Keep the short claim names ("sub", "role") instead of long XML-namespace names.
                options.MapInboundClaims = false;
                // In production the reason of a 401 is not shown in the WWW-Authenticate header.
                options.IncludeErrorDetails = isDevelopment;

                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = JwtTokenService.CreateSigningKey(jwt.Key),
                    // Only HS256 is accepted: a token with "alg": "none" or another algorithm is rejected.
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    ValidateLifetime = true,
                    RequireExpirationTime = true,
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = JwtClaimNames.Name,
                    RoleClaimType = JwtClaimNames.Role
                };

                options.Events = new JwtBearerEvents
                {
                    // The signature is valid - now check on the server that the session was not logged out.
                    // This is what makes logout work immediately, not only after the token expires.
                    OnTokenValidated = async context =>
                    {
                        string? sessionClaim = context.Principal?.FindFirst(JwtClaimNames.SessionId)?.Value;
                        string? userClaim = context.Principal?.FindFirst(JwtClaimNames.Subject)?.Value;

                        if (!Guid.TryParse(sessionClaim, out Guid sessionId) || !int.TryParse(userClaim, out int userId))
                        {
                            context.Fail("Token has no session.");
                            return;
                        }

                        AuthService authService = context.HttpContext.RequestServices.GetRequiredService<AuthService>();
                        if (!await authService.IsSessionActiveAsync(sessionId, userId, context.HttpContext.RequestAborted))
                        {
                            context.Fail("Session has been revoked or has expired.");
                        }
                    }
                };
            });

        services.AddAuthorization(options =>
        {
            // Every endpoint needs a valid token unless it is marked [AllowAnonymous].
            // Forgetting [Authorize] on a new controller can therefore never open it to everyone.
            options.FallbackPolicy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build();

            options.AddPolicy(Policies.AdminOnly, policy =>
                policy.RequireRole(nameof(UserRole.Admin)));

            options.AddPolicy(Policies.ModeratorOrAdmin, policy =>
                policy.RequireRole(nameof(UserRole.Moderator), nameof(UserRole.Admin)));
        });

        return services;
    }
}
