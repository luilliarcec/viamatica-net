using Viamatica.Domain.Common;
using Viamatica.Domain.Common.ValueObjects;

namespace Viamatica.Domain.Identity;

/// <summary>Usuario interno del sistema (administrador, gestor o cajero). Raíz de agregado.</summary>
public sealed class User : AuditableEntity<int>
{
    public const int MaxFailedLoginAttempts = 3;

    private User()
    {
    }

    public string Username { get; private set; } = null!;
    public string Email { get; private set; } = null!;
    public string Identification { get; private set; } = null!;
    public string FirstName { get; private set; } = null!;
    public string LastName { get; private set; } = null!;
    public string PasswordHash { get; private set; } = null!;
    public int RoleId { get; private set; }
    public Role Role { get; private set; } = null!;
    public string StatusId { get; private set; } = null!;
    public UserStatus Status { get; private set; } = null!;
    public int? ApprovedBy { get; private set; }
    public DateTimeOffset? ApprovedAt { get; private set; }
    public int FailedLoginAttempts { get; private set; }
    public DateTimeOffset? LastLoginAt { get; private set; }

    public string FullName => $"{FirstName} {LastName}";
    public bool IsPendingApproval => StatusId == UserStatus.PendingApproval;

    /// <summary>
    /// Alta de un gestor o cajero. Si lo crea un administrador queda activo y aprobado;
    /// si lo crea un gestor queda pendiente de aprobación.
    /// </summary>
    public static User Create(
        Username username,
        EmailAddress email,
        Identification identification,
        PersonName firstName,
        PersonName lastName,
        string passwordHash,
        Role role,
        UserActor creator,
        DateTimeOffset now)
    {
        EnsureManageableRole(role);

        var user = new User
        {
            Username = username.Value,
            Email = email.Value,
            Identification = identification.Value,
            FirstName = firstName.Value,
            LastName = lastName.Value,
            PasswordHash = passwordHash,
            RoleId = role.Id,
            Role = role,
            CreatedBy = creator.Id,
        };

        if (creator.IsAdmin)
        {
            user.StatusId = UserStatus.Active;
            user.ApprovedBy = creator.Id;
            user.ApprovedAt = now;
        }
        else if (creator.IsGestor)
        {
            user.StatusId = UserStatus.PendingApproval;
        }
        else
        {
            throw DomainException.Forbidden("user.create.forbidden", "Solo administradores y gestores pueden crear usuarios.");
        }

        return user;
    }

    /// <summary>Alta del administrador inicial (solo para el seed).</summary>
    public static User CreateAdministrator(
        Username username,
        EmailAddress email,
        Identification identification,
        PersonName firstName,
        PersonName lastName,
        string passwordHash,
        Role adminRole,
        DateTimeOffset now) => new()
        {
            Username = username.Value,
            Email = email.Value,
            Identification = identification.Value,
            FirstName = firstName.Value,
            LastName = lastName.Value,
            PasswordHash = passwordHash,
            RoleId = adminRole.Id,
            Role = adminRole,
            StatusId = UserStatus.Active,
            ApprovedAt = now,
        };

    public void UpdateProfile(EmailAddress email, Identification identification, PersonName firstName, PersonName lastName, Role role)
    {
        EnsureManageableRole(Role);
        EnsureManageableRole(role);

        Email = email.Value;
        Identification = identification.Value;
        FirstName = firstName.Value;
        LastName = lastName.Value;
        RoleId = role.Id;
        Role = role;
    }

    public void Approve(UserActor approver, DateTimeOffset now)
    {
        EnsureAdmin(approver);
        EnsurePendingApproval();

        StatusId = UserStatus.Active;
        ApprovedBy = approver.Id;
        ApprovedAt = now;
    }

    public void EnsurePendingApproval()
    {
        if (!IsPendingApproval)
        {
            throw DomainException.Conflict("user.not_pending", "El usuario no está pendiente de aprobación.");
        }
    }

    public void ChangeStatus(string statusId)
    {
        EnsureManageableRole(Role);

        if (!UserStatus.Assignable.Contains(statusId))
        {
            throw DomainException.Validation("user.status.invalid", "El estado debe ser ACT, INA o BLO.", "status");
        }

        if (IsPendingApproval)
        {
            throw DomainException.Conflict("user.pending_approval", "El usuario está pendiente de aprobación: apruébelo o recháselo.");
        }

        StatusId = statusId;
        if (statusId == UserStatus.Active)
        {
            FailedLoginAttempts = 0;
        }
    }

    /// <summary>Verifica que el usuario pueda iniciar sesión.</summary>
    public void EnsureCanLogin()
    {
        switch (StatusId)
        {
            case UserStatus.Active:
                return;
            case UserStatus.PendingApproval:
                throw DomainException.Forbidden("auth.pending_approval", "La cuenta está pendiente de aprobación por un administrador.");
            case UserStatus.Blocked:
                throw DomainException.Forbidden("auth.blocked", "La cuenta está bloqueada. Recupere su contraseña o contacte a un administrador.");
            default:
                throw DomainException.Forbidden("auth.inactive", "La cuenta está inactiva.");
        }
    }

    /// <summary>Registra un intento fallido. Devuelve <c>true</c> si con este intento se bloqueó la cuenta.</summary>
    public bool RegisterFailedLogin()
    {
        if (StatusId != UserStatus.Active)
        {
            return false;
        }

        FailedLoginAttempts++;
        if (FailedLoginAttempts < MaxFailedLoginAttempts)
        {
            return false;
        }

        StatusId = UserStatus.Blocked;
        return true;
    }

    public void RegisterSuccessfulLogin(DateTimeOffset now)
    {
        FailedLoginAttempts = 0;
        LastLoginAt = now;
    }

    /// <summary>Cambia la contraseña (ya validada y con hash). Desbloquea la cuenta si estaba bloqueada.</summary>
    public void ChangePassword(string passwordHash)
    {
        PasswordHash = passwordHash;
        FailedLoginAttempts = 0;
        if (StatusId == UserStatus.Blocked)
        {
            StatusId = UserStatus.Active;
        }
    }

    public void EnsureCanBeDeletedBy(UserActor actor)
    {
        EnsureAdmin(actor);
        EnsureManageableRole(Role);
        if (actor.Id == Id)
        {
            throw DomainException.Conflict("user.delete_self", "No puede eliminar su propio usuario.");
        }
    }

    private static void EnsureAdmin(UserActor actor)
    {
        if (!actor.IsAdmin)
        {
            throw DomainException.Forbidden("user.admin_required", "Solo un administrador puede realizar esta acción.");
        }
    }

    private static void EnsureManageableRole(Role role)
    {
        if (role.IsAdmin)
        {
            throw DomainException.Forbidden("user.admin_not_manageable", "Los administradores no se crean ni se modifican desde esta opción.");
        }
    }
}
