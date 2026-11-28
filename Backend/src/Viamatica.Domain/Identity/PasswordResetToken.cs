using Viamatica.Domain.Common;

namespace Viamatica.Domain.Identity;

/// <summary>Token de un solo uso para restablecer la contraseña. Solo se guarda su hash.</summary>
public sealed class PasswordResetToken : Entity<int>
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(30);

    private PasswordResetToken()
    {
    }

    public int UserId { get; private set; }
    public string TokenHash { get; private set; } = null!;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }
    public DateTimeOffset? UsedAt { get; private set; }

    public static PasswordResetToken Issue(int userId, string tokenHash, DateTimeOffset now) => new()
    {
        UserId = userId,
        TokenHash = tokenHash,
        CreatedAt = now,
        ExpiresAt = now.Add(Lifetime),
    };

    public void Redeem(DateTimeOffset now)
    {
        if (UsedAt is not null || ExpiresAt <= now)
        {
            throw DomainException.Validation("auth.reset_token.invalid", "El enlace de recuperación venció o ya fue usado.", "token");
        }

        UsedAt = now;
    }
}
