using System.Security.Cryptography;
using System.Text;
using FluentValidation;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Viamatica.Application.Abstractions;
using Viamatica.Application.Common;
using Viamatica.Domain.CashManagement;
using Viamatica.Domain.Common;
using Viamatica.Domain.Identity;

namespace Viamatica.Application.Identity;

/// <summary>Inicio y cierre de sesión, perfil y recuperación de contraseña.</summary>
public sealed class AuthService(
    IUserRepository users,
    IUserSessionRepository sessions,
    IPasswordResetTokenRepository resetTokens,
    ICashRepository cashes,
    IUserQueries userQueries,
    IUnitOfWork unitOfWork,
    IPasswordHasher passwordHasher,
    ITokenService tokenService,
    IEmailSender emailSender,
    ICurrentUser currentUser,
    IClock clock,
    ISecurityEventLog securityLog,
    IOptions<PortalOptions> portalOptions,
    IValidator<LoginRequest> loginValidator,
    IValidator<ForgotPasswordRequest> forgotValidator,
    IValidator<ResetPasswordRequest> resetValidator,
    ILogger<AuthService> logger)
{
    private static readonly Error InvalidCredentials =
        Error.Unauthorized("auth.invalid_credentials", "Usuario o contraseña incorrectos.");

    public async Task<Result<LoginResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        if (await loginValidator.ValidateRequestAsync(request, cancellationToken) is { } validationError)
        {
            return validationError;
        }

        var ip = currentUser.IpAddress;
        var user = await users.GetByUsernameAsync(request.Username.Trim(), cancellationToken);
        if (user is null)
        {
            securityLog.LoginFailed(request.Username, "usuario inexistente", 0, ip);
            return InvalidCredentials;
        }

        if (user.StatusId == UserStatus.Blocked)
        {
            securityLog.LoginFailed(user.Username, "cuenta bloqueada", user.FailedLoginAttempts, ip);
            return Error.Forbidden("auth.blocked", "La cuenta está bloqueada. Recupere su contraseña o contacte a un administrador.");
        }

        if (!passwordHasher.Verify(user.PasswordHash, request.Password))
        {
            return await RegisterFailedLoginAsync(user, ip, cancellationToken);
        }

        try
        {
            user.EnsureCanLogin();
        }
        catch (DomainException ex)
        {
            securityLog.LoginFailed(user.Username, ex.Message, user.FailedLoginAttempts, ip);
            return Error.Forbidden(ex.Code, ex.Message);
        }

        var now = clock.Now;
        foreach (var previous in await sessions.GetActiveByUserAsync(user.Id, now, cancellationToken))
        {
            previous.End(SessionEndReasons.NewLogin, now);
        }

        var session = UserSession.Start(user.Id, now, tokenService.Lifetime, ip, currentUser.UserAgent);
        sessions.Add(session);
        user.RegisterSuccessfulLogin(now);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var token = tokenService.Create(user, session);
        securityLog.LoginSucceeded(user, session.Id, ip);

        return new LoginResponse(
            token.Token,
            token.ExpiresAt,
            new AuthenticatedUserDto(user.Id, user.Username, user.FirstName, user.LastName, user.Email, new RoleDto(user.Role.Id, user.Role.Code, user.Role.Name)));
    }

    public async Task<Result> LogoutAsync(CancellationToken cancellationToken = default)
    {
        var now = clock.Now;
        var session = await sessions.GetByIdAsync(currentUser.SessionId, cancellationToken);
        session?.End(SessionEndReasons.Logout, now);

        var openedCash = await cashes.GetOpenedByUserAsync(currentUser.Id, cancellationToken);
        openedCash?.Release();

        await unitOfWork.SaveChangesAsync(cancellationToken);
        securityLog.Logout(currentUser.Id, currentUser.SessionId, currentUser.IpAddress);
        return Result.Success();
    }

    public async Task<Result<ProfileDto>> GetProfileAsync(CancellationToken cancellationToken = default)
    {
        var profile = await userQueries.GetProfileAsync(currentUser.Id, cancellationToken);
        return profile is null ? Error.NotFound("user") : profile;
    }

    /// <summary>Envía el enlace de recuperación. Responde igual exista o no el correo.</summary>
    public async Task<Result> ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken = default)
    {
        if (await forgotValidator.ValidateRequestAsync(request, cancellationToken) is { } validationError)
        {
            return validationError;
        }

        var user = await users.GetByEmailAsync(request.Email.Trim(), cancellationToken);
        securityLog.PasswordResetRequested(request.Email, user is not null, currentUser.IpAddress);
        if (user is null)
        {
            return Result.Success();
        }

        var rawToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .Replace('+', '-').Replace('/', '_').TrimEnd('=');
        resetTokens.Add(PasswordResetToken.Issue(user.Id, HashToken(rawToken), clock.Now));
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var link = $"{portalOptions.Value.BaseUrl.TrimEnd('/')}/auth/reset-password?token={rawToken}";
        try
        {
            await emailSender.SendAsync(
                new EmailMessage(
                    user.Email,
                    "Recuperación de contraseña",
                    $"<p>Hola {user.FirstName},</p><p>Para restablecer tu contraseña ingresa al siguiente enlace (válido por 30 minutos):</p><p><a href=\"{link}\">{link}</a></p><p>Si no lo solicitaste, ignora este correo.</p>"),
                cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "No se pudo enviar el correo de recuperación al usuario {UserId}", user.Id);
        }

        return Result.Success();
    }

    public async Task<Result> ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default)
    {
        if (await resetValidator.ValidateRequestAsync(request, cancellationToken) is { } validationError)
        {
            return validationError;
        }

        var now = clock.Now;
        var token = await resetTokens.GetByHashAsync(HashToken(request.Token.Trim()), cancellationToken);
        if (token is null)
        {
            return Error.Validation("auth.reset_token.invalid", "El enlace de recuperación venció o ya fue usado.");
        }

        token.Redeem(now);
        var user = await users.GetByIdAsync(token.UserId, cancellationToken);
        if (user is null)
        {
            return Error.Validation("auth.reset_token.invalid", "El enlace de recuperación venció o ya fue usado.");
        }

        user.ChangePassword(passwordHasher.Hash(request.NewPassword));
        foreach (var session in await sessions.GetActiveByUserAsync(user.Id, now, cancellationToken))
        {
            session.End(SessionEndReasons.PasswordReset, now);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        securityLog.PasswordResetCompleted(user.Id, currentUser.IpAddress);
        return Result.Success();
    }

    private async Task<Result<LoginResponse>> RegisterFailedLoginAsync(User user, string? ip, CancellationToken cancellationToken)
    {
        var locked = user.RegisterFailedLogin();
        await unitOfWork.SaveChangesAsync(cancellationToken);
        securityLog.LoginFailed(user.Username, "contraseña incorrecta", user.FailedLoginAttempts, ip);

        if (!locked)
        {
            return InvalidCredentials;
        }

        securityLog.UserLocked(user, ip);
        return Error.Forbidden("auth.blocked", $"La cuenta se bloqueó por {User.MaxFailedLoginAttempts} intentos fallidos. Recupere su contraseña o contacte a un administrador.");
    }

    private static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
