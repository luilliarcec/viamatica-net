using FluentValidation;
using Viamatica.Application.Abstractions;
using Viamatica.Application.Common;
using Viamatica.Domain.CashManagement;
using Viamatica.Domain.Common;

namespace Viamatica.Application.CashManagement;

/// <summary>Asignación de turnos por caja (gestor) y cola de turnos (cajero).</summary>
public sealed class TurnService(
    ITurnRepository turns,
    ICashRepository cashes,
    IAttentionTypeRepository attentionTypes,
    ITurnCodeGenerator codeGenerator,
    ITurnQueries queries,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IClock clock,
    IValidator<CreateTurnRequest> createValidator)
{
    public Task<PagedResult<TurnDto>> GetPagedAsync(TurnFilter filter, CancellationToken cancellationToken = default) =>
        queries.GetPagedAsync(filter, cancellationToken);

    public async Task<Result<TurnDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        await queries.GetByIdAsync(id, cancellationToken) is { } turn ? turn : Error.NotFound("turn");

    /// <summary>Turnos pendientes de la caja que el cajero actual tiene abierta (vacío si no tiene ninguna).</summary>
    public async Task<IReadOnlyList<TurnDto>> GetQueueAsync(CancellationToken cancellationToken = default)
    {
        var cash = await cashes.GetOpenedByUserAsync(currentUser.Id, cancellationToken);
        return cash is null ? [] : await queries.GetPendingByCashAsync(cash.Id, cancellationToken);
    }

    public async Task<Result<TurnDto>> CreateAsync(CreateTurnRequest request, CancellationToken cancellationToken = default)
    {
        if (await createValidator.ValidateRequestAsync(request, cancellationToken) is { } validationError)
        {
            return validationError;
        }

        var cash = await cashes.GetByIdAsync(request.CashId, cancellationToken);
        if (cash is null)
        {
            return Error.NotFound("cash");
        }

        var attentionType = await attentionTypes.GetByIdAsync(request.AttentionTypeCode, cancellationToken);
        if (attentionType is null)
        {
            return Error.Validation("turn.attention_type.invalid", "El tipo de atención no existe.");
        }

        cash.EnsureActive();
        var code = await codeGenerator.NextAsync(attentionType.Id, clock.Today, cancellationToken);
        var turn = Turn.Assign(code, cash, attentionType, currentUser.Id, clock.Now);

        turns.Add(turn);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(turn.Id, cancellationToken);
    }

    public async Task<Result<TurnDto>> ReassignAsync(int id, ReassignTurnRequest request, CancellationToken cancellationToken = default)
    {
        var turn = await turns.GetByIdAsync(id, cancellationToken);
        if (turn is null)
        {
            return Error.NotFound("turn");
        }

        var cash = await cashes.GetByIdAsync(request.CashId, cancellationToken);
        if (cash is null)
        {
            return Error.NotFound("cash");
        }

        turn.ReassignTo(cash);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task<Result> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var turn = await turns.GetByIdAsync(id, cancellationToken);
        if (turn is null)
        {
            return Error.NotFound("turn");
        }

        turn.EnsureCanBeDeleted();
        turns.Remove(turn);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
