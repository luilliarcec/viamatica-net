using FluentValidation;
using Viamatica.Application.Abstractions;
using Viamatica.Application.Common;
using Viamatica.Domain.CashManagement;
using Viamatica.Domain.Common;
using Viamatica.Domain.Customers;

namespace Viamatica.Application.CashManagement;

/// <summary>Atención de turnos por el cajero que tiene la caja abierta.</summary>
public sealed class AttentionService(
    IAttentionRepository attentions,
    ITurnRepository turns,
    ICashRepository cashes,
    IClientRepository clients,
    IAttentionQueries queries,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IClock clock,
    IValidator<FinishAttentionRequest> finishValidator)
{
    public Task<PagedResult<AttentionDto>> GetPagedAsync(AttentionFilter filter, CancellationToken cancellationToken = default) =>
        queries.GetPagedAsync(filter, currentUser.Actor.IsAdmin ? null : currentUser.Id, cancellationToken);

    public async Task<Result<AttentionDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var attention = await queries.GetByIdAsync(id, cancellationToken);
        var visible = attention is not null && (currentUser.Actor.IsAdmin || attention.Cashier.Id == currentUser.Id);
        return visible ? attention! : Error.NotFound("attention");
    }

    public Task<AttentionDto?> GetCurrentAsync(CancellationToken cancellationToken = default) =>
        queries.GetInProgressAsync(currentUser.Id, cancellationToken);

    public async Task<Result<AttentionDto>> StartAsync(StartAttentionRequest request, CancellationToken cancellationToken = default)
    {
        var cashierId = currentUser.Id;
        if (await attentions.GetInProgressByCashierAsync(cashierId, cancellationToken) is not null)
        {
            return Error.Conflict("attention.in_progress", "Ya tiene una atención en curso. Finalícela antes de iniciar otra.");
        }

        var turn = await turns.GetByIdAsync(request.TurnId, cancellationToken);
        if (turn is null)
        {
            return Error.NotFound("turn");
        }

        var client = await clients.GetByIdAsync(request.ClientId, cancellationToken);
        if (client is null)
        {
            return Error.NotFound("client");
        }

        var cash = await cashes.GetByIdAsync(turn.CashId, cancellationToken);
        if (cash is null)
        {
            return Error.NotFound("cash");
        }

        var attention = Attention.Start(turn, cash, client.Id, cashierId, clock.Now);
        attentions.Add(attention);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(attention.Id, cancellationToken);
    }

    public async Task<Result<AttentionDto>> FinishAsync(int id, FinishAttentionRequest request, CancellationToken cancellationToken = default)
    {
        if (await finishValidator.ValidateRequestAsync(request, cancellationToken) is { } validationError)
        {
            return validationError;
        }

        var attention = await attentions.GetByIdAsync(id, cancellationToken);
        if (attention is null)
        {
            return Error.NotFound("attention");
        }

        attention.Finish(request.Attended, request.Notes, currentUser.Id, clock.Now);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(id, cancellationToken);
    }
}
