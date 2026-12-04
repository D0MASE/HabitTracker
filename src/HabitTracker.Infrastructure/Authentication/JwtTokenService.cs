using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using HabitTracker.Application.Interfaces;
using HabitTracker.Domain;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace HabitTracker.Infrastructure.Authentication;

/// <summary>
/// Creates the tokens. The access token is a JWT signed with HMAC-SHA256 (HS256):
/// header.payload.signature, where the signature is computed with the secret key,
/// so the client can read the claims but cannot change them (e.g. raise its role).
/// </summary>
public sealed class JwtTokenService : ITokenService
{
    private readonly JwtOptions _options;
    private readonly SigningCredentials _signingCredentials;
    private readonly JsonWebTokenHandler _tokenHandler = new();

    public JwtTokenService(IOptions<JwtOptions> options)
    {
        _options = options.Value;
        _signingCredentials = new SigningCredentials(CreateSigningKey(_options.Key), SecurityAlgorithms.HmacSha256);
    }

    public TimeSpan RefreshTokenLifetime => TimeSpan.FromDays(_options.RefreshTokenDays);

    public static SymmetricSecurityKey CreateSigningKey(string key)
    {
        return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
    }

    public AccessToken CreateAccessToken(User user, Guid sessionId, DateTime now)
    {
        DateTime expiresAt = now.AddMinutes(_options.AccessTokenMinutes);

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            IssuedAt = now,
            NotBefore = now,
            Expires = expiresAt,
            SigningCredentials = _signingCredentials,
            Subject = new ClaimsIdentity(
            [
                new Claim(JwtClaimNames.Subject, user.Id.ToString()),
                new Claim(JwtClaimNames.Email, user.Email),
                new Claim(JwtClaimNames.Name, user.NickName),
                new Claim(JwtClaimNames.Role, user.Role.ToString()),
                new Claim(JwtClaimNames.SessionId, sessionId.ToString()),
                new Claim(JwtClaimNames.TokenId, Guid.NewGuid().ToString())
            ])
        };

        return new AccessToken(_tokenHandler.CreateToken(descriptor), expiresAt);
    }

    public string GenerateRefreshToken()
    {
        // 64 bytes from a cryptographically secure generator -> impossible to guess.
        return Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(64));
    }

    public string HashRefreshToken(string refreshToken)
    {
        // The database stores only this hash. If the database leaks, the tokens cannot be used.
        // (A fast hash is enough here: the token is long and random, unlike a password.)
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken));
        return Convert.ToHexString(hash);
    }
}
