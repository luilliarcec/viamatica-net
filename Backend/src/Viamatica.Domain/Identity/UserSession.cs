using Viamatica.Domain.Common;

namespace Viamatica.Domain.Identity;

/// <summary>Sesión iniciada por un usuario. El token JWT lleva su id en el claim <c>sid</c>.</summary>
public sealed class UserSession : Entity<Guid>
{
    private UserSession()
    {
    }

    public int UserId { get; private set; }
    public DateTimeOffset StartedAt { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }
    public DateTimeOffset? EndedAt { get; private set; }
    public string? EndReason { get; private set; }
    public string? IpAddress { get; private set; }
    public string? UserAgent { get; private set; }

    public static UserSession Start(int userId, DateTimeOffset now, TimeSpan lifetime, string? ipAddress, string? userAgent) => new()
    {
        Id = Guid.NewGuid(),
        UserId = userId,
        StartedAt = now,
        ExpiresAt = now.Add(lifetime),
        IpAddress = ipAddress?[..Math.Min(ipAddress.Length, 64)],
        UserAgent = userAgent?[..Math.Min(userAgent.Length, 256)],
    };

    public bool IsActive(DateTimeOffset now) => EndedAt is null && ExpiresAt > now;

    public void End(string reason, DateTimeOffset now)
    {
        if (EndedAt is not null)
        {
            return;
        }

        EndedAt = now;
        EndReason = reason;
    }
}

public static class SessionEndReasons
{
    public const string Logout = "LOGOUT";
    public const string NewLogin = "NEW_LOGIN";
    public const string StatusChanged = "STATUS_CHANGED";
    public const string PasswordReset = "PASSWORD_RESET";
}
