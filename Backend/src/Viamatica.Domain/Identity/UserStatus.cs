using Viamatica.Domain.Common;

namespace Viamatica.Domain.Identity;

/// <summary>Estado de un usuario (tabla <c>userstatus</c>).</summary>
public sealed class UserStatus : Entity<string>
{
    public const string Active = "ACT";
    public const string Inactive = "INA";
    public const string Blocked = "BLO";
    public const string PendingApproval = "PEN";

    private UserStatus()
    {
    }

    public UserStatus(string id, string description)
    {
        Id = id;
        Description = description;
    }

    public string Description { get; private set; } = null!;

    /// <summary>Estados que un administrador puede asignar manualmente.</summary>
    public static readonly IReadOnlySet<string> Assignable = new HashSet<string>(StringComparer.Ordinal) { Active, Inactive, Blocked };
}
