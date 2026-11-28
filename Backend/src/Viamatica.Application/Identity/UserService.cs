using FluentValidation;
using Viamatica.Application.Abstractions;
using Viamatica.Application.Common;
using Viamatica.Domain.CashManagement;
using Viamatica.Domain.Common;
using Viamatica.Domain.Common.ValueObjects;
using Viamatica.Domain.Identity;

namespace Viamatica.Application.Identity;

/// <summary>Mantenimiento, aprobación y carga masiva de usuarios gestores y cajeros.</summary>
public sealed class UserService(
    IUserRepository users,
    IRoleRepository roles,
    IUserSessionRepository sessions,
    ICashRepository cashes,
    IUserQueries queries,
    IUnitOfWork unitOfWork,
    IPasswordHasher passwordHasher,
    ISpreadsheetReader spreadsheetReader,
    ICurrentUser currentUser,
    IClock clock,
    IValidator<CreateUserRequest> createValidator,
    IValidator<UpdateUserRequest> updateValidator,
    IValidator<ChangeUserStatusRequest> statusValidator)
{
    public Task<PagedResult<UserDto>> GetPagedAsync(UserFilter filter, CancellationToken cancellationToken = default) =>
        queries.GetPagedAsync(filter, CreatorScope(), cancellationToken);

    public async Task<Result<UserDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var user = await queries.GetByIdAsync(id, cancellationToken);
        var scope = CreatorScope();
        return user is null || (scope is not null && user.CreatedBy?.Id != scope) ? Error.NotFound("user") : user;
    }

    public Task<IReadOnlyList<UserDto>> GetPendingApprovalAsync(CancellationToken cancellationToken = default) =>
        queries.GetPendingApprovalAsync(CreatorScope(), cancellationToken);

    public Task<IReadOnlyList<UserDto>> GetActiveCashiersAsync(CancellationToken cancellationToken = default) =>
        queries.GetActiveCashiersAsync(cancellationToken);

    public async Task<Result<UserDto>> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken = default)
    {
        var created = await CreateCoreAsync(request, cancellationToken);
        return created.IsSuccess ? await ToDtoAsync(created.Value, cancellationToken) : created.Error!;
    }

    public async Task<Result<UserDto>> UpdateAsync(int id, UpdateUserRequest request, CancellationToken cancellationToken = default)
    {
        if (await updateValidator.ValidateRequestAsync(request, cancellationToken) is { } validationError)
        {
            return validationError;
        }

        var user = await users.GetByIdAsync(id, cancellationToken);
        if (user is null)
        {
            return Error.NotFound("user");
        }

        var role = await roles.GetByIdAsync(request.RoleId, cancellationToken);
        if (role is null)
        {
            return Error.Validation("user.role.invalid", "El rol indicado no existe.");
        }

        if (await users.EmailExistsAsync(request.Email, id, cancellationToken))
        {
            return Error.Conflict("user.email.duplicated", "El correo ya está registrado por otro usuario.");
        }

        if (await users.IdentificationExistsAsync(request.Identification, id, cancellationToken))
        {
            return Error.Conflict("user.identification.duplicated", "La identificación ya está registrada por otro usuario.");
        }

        user.UpdateProfile(
            EmailAddress.Create(request.Email),
            Identification.Create(request.Identification),
            PersonName.Create(request.FirstName, "firstName", "Los nombres"),
            PersonName.Create(request.LastName, "lastName", "Los apellidos"),
            role);

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await ToDtoAsync(user, cancellationToken);
    }

    public async Task<Result> ChangeStatusAsync(int id, ChangeUserStatusRequest request, CancellationToken cancellationToken = default)
    {
        if (await statusValidator.ValidateRequestAsync(request, cancellationToken) is { } validationError)
        {
            return validationError;
        }

        var user = await users.GetByIdAsync(id, cancellationToken);
        if (user is null)
        {
            return Error.NotFound("user");
        }

        user.ChangeStatus(request.Status);
        if (request.Status != UserStatus.Active)
        {
            await EndSessionsAndReleaseCashAsync(user.Id, SessionEndReasons.StatusChanged, cancellationToken);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> ApproveAsync(int id, CancellationToken cancellationToken = default)
    {
        var user = await users.GetByIdAsync(id, cancellationToken);
        if (user is null)
        {
            return Error.NotFound("user");
        }

        user.Approve(currentUser.Actor, clock.Now);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    /// <summary>Rechaza un usuario pendiente: se elimina de forma lógica.</summary>
    public async Task<Result> RejectAsync(int id, CancellationToken cancellationToken = default)
    {
        if (!currentUser.Actor.IsAdmin)
        {
            return Error.Forbidden("user.admin_required", "Solo un administrador puede rechazar usuarios.");
        }

        var user = await users.GetByIdAsync(id, cancellationToken);
        if (user is null)
        {
            return Error.NotFound("user");
        }

        user.EnsurePendingApproval();
        users.Remove(user);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var user = await users.GetByIdAsync(id, cancellationToken);
        if (user is null)
        {
            return Error.NotFound("user");
        }

        user.EnsureCanBeDeletedBy(currentUser.Actor);
        await EndSessionsAndReleaseCashAsync(user.Id, SessionEndReasons.StatusChanged, cancellationToken);
        foreach (var cash in await cashes.GetAssignedToUserAsync(user.Id, cancellationToken))
        {
            cash.UnassignUser(user.Id);
        }

        users.Remove(user);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    /// <summary>
    /// Carga masiva desde .xlsx o .csv. Columnas (en español o inglés): usuario/username, contrasena/password, correo/email, identificacion/identification,
    /// nombres/firstName, apellidos/lastName, rol/role (GESTOR o CAJERO).
    /// Cada fila se valida y se guarda por separado.
    /// </summary>
    public async Task<Result<BulkUploadResult>> BulkCreateAsync(UploadedFile file, CancellationToken cancellationToken = default)
    {
        if (BulkRows.ValidateFile(file) is { } fileError)
        {
            return fileError;
        }

        var rows = spreadsheetReader.Read(file);
        return await BulkRows.ProcessAsync(rows, async row =>
        {
            var roleCode = row.Get("rol", "role").ToUpperInvariant();
            var role = string.IsNullOrEmpty(roleCode) ? null : await roles.GetByCodeAsync(roleCode, cancellationToken);
            if (role is null)
            {
                return Error.Validation("user.role.invalid", "El rol debe ser GESTOR o CAJERO.");
            }

            var request = new CreateUserRequest(
                row.Get("usuario", "username"),
                row.Get("contrasena", "password"),
                row.Get("correo", "email"),
                row.Get("identificacion", "identification"),
                row.Get("nombres", "firstname"),
                row.Get("apellidos", "lastname"),
                role.Id);

            return await CreateCoreAsync(request, cancellationToken);
        });
    }

    private async Task<Result<User>> CreateCoreAsync(CreateUserRequest request, CancellationToken cancellationToken)
    {
        if (await createValidator.ValidateRequestAsync(request, cancellationToken) is { } validationError)
        {
            return validationError;
        }

        var role = await roles.GetByIdAsync(request.RoleId, cancellationToken);
        if (role is null)
        {
            return Error.Validation("user.role.invalid", "El rol indicado no existe.");
        }

        if (await users.UsernameExistsAsync(request.Username.Trim(), cancellationToken))
        {
            return Error.Conflict("user.username.duplicated", "El nombre de usuario ya está registrado (usuario duplicado).");
        }

        if (await users.EmailExistsAsync(request.Email, null, cancellationToken))
        {
            return Error.Conflict("user.email.duplicated", "El correo ya está registrado por otro usuario.");
        }

        if (await users.IdentificationExistsAsync(request.Identification, null, cancellationToken))
        {
            return Error.Conflict("user.identification.duplicated", "La identificación ya está registrada por otro usuario.");
        }

        var user = User.Create(
            Username.Create(request.Username),
            EmailAddress.Create(request.Email),
            Identification.Create(request.Identification),
            PersonName.Create(request.FirstName, "firstName", "Los nombres"),
            PersonName.Create(request.LastName, "lastName", "Los apellidos"),
            passwordHasher.Hash(request.Password),
            role,
            currentUser.Actor,
            clock.Now);

        users.Add(user);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return user;
    }

    private async Task EndSessionsAndReleaseCashAsync(int userId, string reason, CancellationToken cancellationToken)
    {
        var now = clock.Now;
        foreach (var session in await sessions.GetActiveByUserAsync(userId, now, cancellationToken))
        {
            session.End(reason, now);
        }

        var openedCash = await cashes.GetOpenedByUserAsync(userId, cancellationToken);
        openedCash?.Release();
    }

    private async Task<Result<UserDto>> ToDtoAsync(User user, CancellationToken cancellationToken)
    {
        var dto = await queries.GetByIdAsync(user.Id, cancellationToken);
        return dto is null ? Error.NotFound("user") : dto;
    }

    /// <summary>El administrador ve todos los usuarios; el gestor solo los que creó.</summary>
    private int? CreatorScope() => currentUser.Actor.IsAdmin ? null : currentUser.Id;
}
