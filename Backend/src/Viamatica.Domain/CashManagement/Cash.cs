using Viamatica.Domain.Common;
using Viamatica.Domain.Identity;

namespace Viamatica.Domain.CashManagement;

/// <summary>
/// Caja de atención (tabla <c>cash</c>). Raíz de agregado: controla qué cajeros la manejan
/// (máximo 2) y quién la tiene abierta (uno a la vez).
/// </summary>
public sealed class Cash : AuditableEntity<int>
{
    public const int MaxAssignedUsers = 2;
    public const int DescriptionMaxLength = 50;

    private readonly List<UserCash> _assignments = [];

    private Cash()
    {
    }

    public string Description { get; private set; } = null!;
    public bool IsActive { get; private set; }
    public int? CurrentUserId { get; private set; }
    public DateTimeOffset? OpenedAt { get; private set; }
    public byte[] RowVersion { get; private set; } = [];
    public IReadOnlyCollection<UserCash> Assignments => _assignments;

    public bool IsOpen => CurrentUserId is not null;

    public static Cash Create(string description) => new()
    {
        Description = ValidateDescription(description),
        IsActive = true,
    };

    public void Update(string description, bool isActive)
    {
        if (!isActive && IsOpen)
        {
            throw DomainException.Conflict("cash.in_use", "No se puede desactivar una caja abierta por un cajero.");
        }

        Description = ValidateDescription(description);
        IsActive = isActive;
    }

    public bool IsAssigned(int userId) => _assignments.Exists(a => a.UserId == userId);

    public void AssignUser(User user)
    {
        if (user.Role.Code != RoleCodes.Cajero)
        {
            throw DomainException.Validation("cash.assign.not_cashier", "Solo se pueden asignar usuarios con rol cajero.", "userId");
        }

        if (user.StatusId != UserStatus.Active)
        {
            throw DomainException.Validation("cash.assign.inactive_user", "Solo se pueden asignar usuarios activos.", "userId");
        }

        if (IsAssigned(user.Id))
        {
            throw DomainException.Conflict("cash.assign.duplicated", "El cajero ya está asignado a esta caja.");
        }

        if (_assignments.Count >= MaxAssignedUsers)
        {
            throw DomainException.Conflict("cash.assign.max_users", $"La caja admite máximo {MaxAssignedUsers} cajeros.");
        }

        _assignments.Add(new UserCash(Id, user));
    }

    public void UnassignUser(int userId)
    {
        var assignment = _assignments.Find(a => a.UserId == userId)
            ?? throw DomainException.Conflict("cash.assign.not_found", "El cajero no está asignado a esta caja.");

        if (CurrentUserId == userId)
        {
            throw DomainException.Conflict("cash.in_use", "No se puede quitar al cajero mientras tiene la caja abierta.");
        }

        _assignments.Remove(assignment);
    }

    /// <summary>
    /// Abre la caja para un cajero asignado. Si otro cajero la tiene abierta y su sesión sigue activa, se rechaza:
    /// dos cajeros no pueden operar la misma caja al mismo tiempo.
    /// </summary>
    public void Open(int userId, bool currentHolderHasActiveSession, DateTimeOffset now)
    {
        if (!IsActive)
        {
            throw DomainException.Conflict("cash.inactive", "La caja está inactiva.");
        }

        if (!IsAssigned(userId))
        {
            throw DomainException.Forbidden("cash.not_assigned", "No está asignado a esta caja.");
        }

        if (CurrentUserId == userId)
        {
            return;
        }

        if (CurrentUserId is not null && currentHolderHasActiveSession)
        {
            throw DomainException.Conflict("cash.in_use_by_other", "La caja está abierta por otro cajero.");
        }

        CurrentUserId = userId;
        OpenedAt = now;
    }

    public void Close(int userId)
    {
        if (CurrentUserId != userId)
        {
            throw DomainException.Conflict("cash.not_opened_by_user", "La caja no está abierta por usted.");
        }

        Release();
    }

    /// <summary>Libera la caja sin validar quién la tiene (al cerrar sesión).</summary>
    public void Release()
    {
        CurrentUserId = null;
        OpenedAt = null;
    }

    public void EnsureOpenedBy(int userId)
    {
        if (CurrentUserId != userId)
        {
            throw DomainException.Forbidden("cash.not_opened_by_user", "Debe tener la caja abierta para operar sus turnos.");
        }
    }

    public void EnsureActive()
    {
        if (!IsActive)
        {
            throw DomainException.Conflict("cash.inactive", "La caja está inactiva.");
        }
    }

    public void EnsureCanBeDeleted()
    {
        if (IsOpen)
        {
            throw DomainException.Conflict("cash.in_use", "No se puede eliminar una caja abierta por un cajero.");
        }
    }

    private static string ValidateDescription(string? description)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            throw DomainException.Validation("cash.description.required", "La descripción de la caja es obligatoria.", "description");
        }

        var trimmed = description.Trim();
        return trimmed.Length <= DescriptionMaxLength
            ? trimmed
            : throw DomainException.Validation("cash.description.length", $"La descripción no puede superar {DescriptionMaxLength} caracteres.", "description");
    }
}

/// <summary>Asignación de un cajero a una caja (tabla <c>usercash</c>).</summary>
public sealed class UserCash : AuditableEntity<int>
{
    private UserCash()
    {
    }

    internal UserCash(int cashId, User user)
    {
        CashId = cashId;
        UserId = user.Id;
        User = user;
    }

    public int CashId { get; private set; }
    public int UserId { get; private set; }
    public User User { get; private set; } = null!;
}
