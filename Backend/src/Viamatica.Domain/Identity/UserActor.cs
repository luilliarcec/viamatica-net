namespace Viamatica.Domain.Identity;

/// <summary>Usuario que ejecuta una acción, con su rol.</summary>
public sealed record UserActor(int Id, string RoleCode)
{
    public bool IsAdmin => RoleCode == RoleCodes.Admin;
    public bool IsGestor => RoleCode == RoleCodes.Gestor;
    public bool IsCajero => RoleCode == RoleCodes.Cajero;
}
