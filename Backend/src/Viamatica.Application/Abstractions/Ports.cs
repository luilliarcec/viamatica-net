using Viamatica.Application.Common;
using Viamatica.Domain.Identity;

namespace Viamatica.Application.Abstractions;

/// <summary>Usuario autenticado de la petición actual.</summary>
public interface ICurrentUser
{
    bool IsAuthenticated { get; }
    int Id { get; }
    string RoleCode { get; }
    Guid SessionId { get; }
    string? IpAddress { get; }
    string? UserAgent { get; }

    UserActor Actor => new(Id, RoleCode);
}

/// <summary>Reloj del negocio (zona horaria configurada).</summary>
public interface IClock
{
    DateTimeOffset Now { get; }

    DateOnly Today { get; }

    /// <summary>Rango [inicio del día <paramref name="from"/>, inicio del día siguiente a <paramref name="to"/>).</summary>
    (DateTimeOffset Start, DateTimeOffset End) DayRange(DateOnly from, DateOnly to);
}

public interface IPasswordHasher
{
    string Hash(string password);

    bool Verify(string hash, string password);
}

public sealed record AccessToken(string Token, DateTimeOffset ExpiresAt);

public interface ITokenService
{
    TimeSpan Lifetime { get; }

    AccessToken Create(User user, UserSession session);
}

public sealed record EmailMessage(string To, string Subject, string HtmlBody);

public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}

/// <summary>Lee un .xlsx o .csv con encabezados en la primera fila. Las claves no distinguen mayúsculas.</summary>
public interface ISpreadsheetReader
{
    IReadOnlyList<IReadOnlyDictionary<string, string?>> Read(UploadedFile file);
}

/// <summary>Registro de eventos de seguridad (log <c>Security</c>).</summary>
public interface ISecurityEventLog
{
    void LoginSucceeded(User user, Guid sessionId, string? ipAddress);

    void LoginFailed(string username, string reason, int failedAttempts, string? ipAddress);

    void UserLocked(User user, string? ipAddress);

    void Logout(int userId, Guid sessionId, string? ipAddress);

    void PasswordResetRequested(string email, bool userFound, string? ipAddress);

    void PasswordResetCompleted(int userId, string? ipAddress);
}

public sealed class PortalOptions
{
    public const string SectionName = "Portal";

    /// <summary>URL pública del frontend, usada en los enlaces de los correos.</summary>
    public string BaseUrl { get; set; } = "http://localhost:4200";
}
