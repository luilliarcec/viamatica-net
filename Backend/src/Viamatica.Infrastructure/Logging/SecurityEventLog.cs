using Microsoft.Extensions.Logging;
using Viamatica.Application.Abstractions;
using Viamatica.Domain.Identity;

namespace Viamatica.Infrastructure.Logging;

/// <summary>Eventos de seguridad (inicios de sesión, bloqueos, recuperación) con <c>LogCategory = Security</c>.</summary>
public sealed class SecurityEventLog(ILogger<SecurityEventLog> logger) : ISecurityEventLog
{
    public void LoginSucceeded(User user, Guid sessionId, string? ipAddress)
    {
        using var _ = logger.BeginScope(LogCategories.Scope(LogCategories.Security));
        logger.LogInformation("Inicio de sesión exitoso: {Username} ({UserId}, rol {Role}), sesión {SessionId}, IP {IpAddress}", user.Username, user.Id, user.Role.Code, sessionId, ipAddress);
    }

    public void LoginFailed(string username, string reason, int failedAttempts, string? ipAddress)
    {
        using var _ = logger.BeginScope(LogCategories.Scope(LogCategories.Security));
        logger.LogWarning("Inicio de sesión fallido: {Username}, motivo {Reason}, intentos fallidos {FailedAttempts}, IP {IpAddress}", username, reason, failedAttempts, ipAddress);
    }

    public void UserLocked(User user, string? ipAddress)
    {
        using var _ = logger.BeginScope(LogCategories.Scope(LogCategories.Security));
        logger.LogWarning("Usuario bloqueado por intentos fallidos: {Username} ({UserId}), IP {IpAddress}", user.Username, user.Id, ipAddress);
    }

    public void Logout(int userId, Guid sessionId, string? ipAddress)
    {
        using var _ = logger.BeginScope(LogCategories.Scope(LogCategories.Security));
        logger.LogInformation("Cierre de sesión: usuario {UserId}, sesión {SessionId}, IP {IpAddress}", userId, sessionId, ipAddress);
    }

    public void PasswordResetRequested(string email, bool userFound, string? ipAddress)
    {
        using var _ = logger.BeginScope(LogCategories.Scope(LogCategories.Security));
        logger.LogInformation("Solicitud de recuperación de contraseña: correo registrado {UserFound}, IP {IpAddress}", userFound, ipAddress);
    }

    public void PasswordResetCompleted(int userId, string? ipAddress)
    {
        using var _ = logger.BeginScope(LogCategories.Scope(LogCategories.Security));
        logger.LogInformation("Contraseña restablecida: usuario {UserId}, IP {IpAddress}", userId, ipAddress);
    }
}
