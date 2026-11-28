using System.Globalization;
using System.Security.Claims;
using Viamatica.Application.Abstractions;
using Viamatica.Infrastructure.Security;

namespace Viamatica.Api.Http;

/// <summary>Usuario autenticado leído de los claims del JWT (ya descifrado por el middleware).</summary>
internal sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private ClaimsPrincipal? Principal => accessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public int Id => int.Parse(Claim(TokenClaims.Subject), CultureInfo.InvariantCulture);

    public string RoleCode => Claim(TokenClaims.Role);

    public Guid SessionId => Guid.Parse(Claim(TokenClaims.Session));

    public string? IpAddress => accessor.HttpContext?.Connection.RemoteIpAddress?.ToString();

    public string? UserAgent => accessor.HttpContext?.Request.Headers.UserAgent.ToString();

    private string Claim(string type) =>
        Principal?.FindFirst(type)?.Value ?? throw new InvalidOperationException("No hay un usuario autenticado en la petición.");
}
