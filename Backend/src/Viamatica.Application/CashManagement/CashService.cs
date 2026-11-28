using FluentValidation;
using Viamatica.Application.Abstractions;
using Viamatica.Application.Common;
using Viamatica.Domain.CashManagement;
using Viamatica.Domain.Common;
using Viamatica.Domain.Identity;

namespace Viamatica.Application.CashManagement;

/// <summary>Cajas, asignación de cajeros y apertura/cierre exclusivo.</summary>
public sealed class CashService(
    ICashRepository cashes,
    IUserRepository users,
    IUserSessionRepository sessions,
    IAttentionRepository attentions,
    ICashQueries queries,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IClock clock,
    IValidator<CreateCashRequest> createValidator,
    IValidator<UpdateCashRequest> updateValidator)
{
    public Task<IReadOnlyList<CashDto>> GetAllAsync(CancellationToken cancellationToken = default) =>
        queries.GetAllAsync(cancellationToken);

    public Task<IReadOnlyList<CashDto>> GetMineAsync(CancellationToken cancellationToken = default) =>
        queries.GetAssignedToAsync(currentUser.Id, cancellationToken);

    public async Task<Result<CashDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        await queries.GetByIdAsync(id, cancellationToken) is { } cash ? cash : Error.NotFound("cash");

    public async Task<Result<CashDto>> CreateAsync(CreateCashRequest request, CancellationToken cancellationToken = default)
    {
        if (await createValidator.ValidateRequestAsync(request, cancellationToken) is { } validationError)
        {
            return validationError;
        }

        var cash = Cash.Create(request.Description);
        cashes.Add(cash);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(cash.Id, cancellationToken);
    }

    public async Task<Result<CashDto>> UpdateAsync(int id, UpdateCashRequest request, CancellationToken cancellationToken = default)
    {
        if (await updateValidator.ValidateRequestAsync(request, cancellationToken) is { } validationError)
        {
            return validationError;
        }

        return await MutateAsync(id, cash => cash.Update(request.Description, request.IsActive), cancellationToken);
    }

    public async Task<Result> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var cash = await cashes.GetByIdAsync(id, cancellationToken);
        if (cash is null)
        {
            return Error.NotFound("cash");
        }

        cash.EnsureCanBeDeleted();
        cashes.Remove(cash);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result<CashDto>> AssignCashierAsync(int id, AssignCashierRequest request, CancellationToken cancellationToken = default)
    {
        var user = await users.GetByIdAsync(request.UserId, cancellationToken);
        if (user is null)
        {
            return Error.NotFound("user");
        }

        return await MutateAsync(id, cash => cash.AssignUser(user), cancellationToken);
    }

    public Task<Result<CashDto>> UnassignCashierAsync(int id, int userId, CancellationToken cancellationToken = default) =>
        MutateAsync(id, cash => cash.UnassignUser(userId), cancellationToken);

    /// <summary>Abre la caja para el cajero actual. Falla si otro cajero con sesión activa la tiene abierta.</summary>
    public async Task<Result<CashDto>> OpenAsync(int id, CancellationToken cancellationToken = default)
    {
        var cash = await cashes.GetByIdAsync(id, cancellationToken);
        if (cash is null)
        {
            return Error.NotFound("cash");
        }

        var userId = currentUser.Id;
        var alreadyOpened = await cashes.GetOpenedByUserAsync(userId, cancellationToken);
        if (alreadyOpened is not null && alreadyOpened.Id != id)
        {
            return Error.Conflict("cash.user_has_open_cash", $"Ya tiene abierta la caja \"{alreadyOpened.Description}\". Ciérrela primero.");
        }

        var now = clock.Now;
        var holderIsActive = cash.CurrentUserId is int holder && holder != userId
            && await sessions.HasActiveSessionAsync(holder, now, cancellationToken);

        cash.Open(userId, holderIsActive, now);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task<Result<CashDto>> CloseAsync(int id, CancellationToken cancellationToken = default)
    {
        if (await attentions.GetInProgressByCashierAsync(currentUser.Id, cancellationToken) is not null)
        {
            return Error.Conflict("cash.attention_in_progress", "Finalice la atención en curso antes de cerrar la caja.");
        }

        return await MutateAsync(id, cash => cash.Close(currentUser.Id), cancellationToken);
    }

    private async Task<Result<CashDto>> MutateAsync(int id, Action<Cash> change, CancellationToken cancellationToken)
    {
        var cash = await cashes.GetByIdAsync(id, cancellationToken);
        if (cash is null)
        {
            return Error.NotFound("cash");
        }

        change(cash);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(id, cancellationToken);
    }
}
