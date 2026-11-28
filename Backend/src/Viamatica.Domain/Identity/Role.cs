using Viamatica.Domain.Common;

namespace Viamatica.Domain.Identity;

/// <summary>Códigos de rol del sistema.</summary>
public static class RoleCodes
{
    public const string Admin = "ADMIN";
    public const string Gestor = "GESTOR";
    public const string Cajero = "CAJERO";
}

/// <summary>Rol de usuario (tabla <c>rol</c>).</summary>
public sealed class Role : Entity<int>
{
    private Role()
    {
    }

    public Role(int id, string code, string name)
    {
        Id = id;
        Code = code;
        Name = name;
    }

    public string Code { get; private set; } = null!;
    public string Name { get; private set; } = null!;

    public bool IsAdmin => Code == RoleCodes.Admin;
}
