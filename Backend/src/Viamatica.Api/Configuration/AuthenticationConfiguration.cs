using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Viamatica.Application.Abstractions;
using Viamatica.Domain.Identity;
using Viamatica.Infrastructure.Security;

namespace Viamatica.Api.Configuration;

internal static class AuthenticationConfiguration
{
    /// <summary>
    /// JWT Bearer que descifra el JWE con la llave del servidor, valida firma, emisor, audiencia y vigencia,
    /// y además exige que la sesión (claim <c>sid</c>) siga activa: cerrar sesión invalida el token.
    /// </summary>
    public static IServiceCollection AddJweAuthentication(this IServiceCollection services)
    {
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((bearer, jwtOptions) =>
            {
                var jwt = jwtOptions.Value;
                bearer.MapInboundClaims = false;
                bearer.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = jwt.Issuer,
                    ValidAudience = jwt.Audience,
                    IssuerSigningKey = jwt.SigningSecurityKey,
                    TokenDecryptionKey = jwt.EncryptionSecurityKey,
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    RequireSignedTokens = true,
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = TokenClaims.Username,
                    RoleClaimType = TokenClaims.Role,
                };
                bearer.Events = new JwtBearerEvents
                {
                    OnTokenValidated = ValidateSessionAsync,
                    OnChallenge = WriteChallengeAsync,
                    OnForbidden = context =>
                    {
                        Logger(context.HttpContext).LogWarning(
                            "Acceso denegado a {Method} {Path} para el usuario {User}",
                            context.Request.Method,
                            context.Request.Path,
                            context.HttpContext.User.Identity?.Name);
                        return Task.CompletedTask;
                    },
                };
            });

        Policies.Register(services.AddAuthorizationBuilder());
        return services;
    }

    private static async Task ValidateSessionAsync(TokenValidatedContext context)
    {
        var services = context.HttpContext.RequestServices;
        var sessionClaim = context.Principal?.FindFirst(TokenClaims.Session)?.Value;
        var session = Guid.TryParse(sessionClaim, out var sessionId)
            ? await services.GetRequiredService<IUserSessionRepository>().GetByIdAsync(sessionId, context.HttpContext.RequestAborted)
            : null;

        if (session is null || !session.IsActive(services.GetRequiredService<IClock>().Now))
        {
            context.Fail("La sesión ya no está activa.");
        }
    }

    private static async Task WriteChallengeAsync(JwtBearerChallengeContext context)
    {
        context.HandleResponse();
        if (context.AuthenticateFailure is not null)
        {
            Logger(context.HttpContext).LogWarning(
                "Token rechazado en {Method} {Path}: {Reason}",
                context.Request.Method,
                context.Request.Path,
                context.AuthenticateFailure.Message);
        }

        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status401Unauthorized,
            Title = "No autenticado",
            Detail = context.AuthenticateFailure is null
                ? "Debe iniciar sesión para acceder a este recurso."
                : "La sesión expiró o no es válida. Inicie sesión nuevamente.",
        };
        problem.Extensions["code"] = "auth.unauthenticated";
        await context.HttpContext.RequestServices.GetRequiredService<IProblemDetailsService>()
            .WriteAsync(new ProblemDetailsContext { HttpContext = context.HttpContext, ProblemDetails = problem });
    }

    private static ILogger Logger(HttpContext context) =>
        context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("Viamatica.Api.Security");
}
