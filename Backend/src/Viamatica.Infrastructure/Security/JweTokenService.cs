using System.Globalization;
using System.Security.Claims;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Viamatica.Application.Abstractions;
using Viamatica.Domain.Identity;

namespace Viamatica.Infrastructure.Security;

/// <summary>Nombres de los claims del token.</summary>
public static class TokenClaims
{
    public const string Subject = JwtRegisteredClaimNames.Sub;
    public const string Username = JwtRegisteredClaimNames.UniqueName;
    public const string Role = "role";
    public const string Session = JwtRegisteredClaimNames.Sid;
}

/// <summary>
/// Emite JWT firmados (HS256) y cifrados (JWE: A256KW + A256CBC-HS512):
/// sin la llave de cifrado del servidor no se pueden leer los claims.
/// </summary>
public sealed class JweTokenService(IOptions<JwtOptions> options) : ITokenService
{
    private readonly JsonWebTokenHandler _handler = new();

    public TimeSpan Lifetime => TimeSpan.FromMinutes(options.Value.LifetimeMinutes);

    public AccessToken Create(User user, UserSession session)
    {
        var settings = options.Value;
        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = settings.Issuer,
            Audience = settings.Audience,
            IssuedAt = session.StartedAt.UtcDateTime,
            NotBefore = session.StartedAt.UtcDateTime,
            Expires = session.ExpiresAt.UtcDateTime,
            Subject = new ClaimsIdentity(
            [
                new Claim(TokenClaims.Subject, user.Id.ToString(CultureInfo.InvariantCulture)),
                new Claim(TokenClaims.Username, user.Username),
                new Claim(TokenClaims.Role, user.Role.Code),
                new Claim(TokenClaims.Session, session.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            ]),
            SigningCredentials = new SigningCredentials(settings.SigningSecurityKey, SecurityAlgorithms.HmacSha256),
            EncryptingCredentials = new EncryptingCredentials(
                settings.EncryptionSecurityKey,
                SecurityAlgorithms.Aes256KW,
                SecurityAlgorithms.Aes256CbcHmacSha512),
        };

        return new AccessToken(_handler.CreateToken(descriptor), session.ExpiresAt);
    }
}
