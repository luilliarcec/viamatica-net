using Viamatica.Domain.Identity;

namespace Viamatica.Api.Configuration;

/// <summary>Políticas de autorización por rol.</summary>
internal static class Policies
{
    public const string Admin = nameof(Admin);
    public const string Gestor = nameof(Gestor);
    public const string Cajero = nameof(Cajero);
    public const string AdminOrGestor = nameof(AdminOrGestor);
    public const string CajeroOrAdmin = nameof(CajeroOrAdmin);

    public static void Register(Microsoft.AspNetCore.Authorization.AuthorizationBuilder builder) => builder
        .AddPolicy(Admin, p => p.RequireRole(RoleCodes.Admin))
        .AddPolicy(Gestor, p => p.RequireRole(RoleCodes.Gestor))
        .AddPolicy(Cajero, p => p.RequireRole(RoleCodes.Cajero))
        .AddPolicy(AdminOrGestor, p => p.RequireRole(RoleCodes.Admin, RoleCodes.Gestor))
        .AddPolicy(CajeroOrAdmin, p => p.RequireRole(RoleCodes.Cajero, RoleCodes.Admin));
}
