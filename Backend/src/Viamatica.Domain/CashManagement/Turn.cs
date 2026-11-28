using Viamatica.Domain.Common;

namespace Viamatica.Domain.CashManagement;

/// <summary>Turno asignado por un gestor a una caja (tabla <c>turn</c>).</summary>
public sealed class Turn : AuditableEntity<int>
{
    private Turn()
    {
    }

    /// <summary>Código del turno (columna <c>description</c>), por ejemplo AC0001.</summary>
    public string Code { get; private set; } = null!;
    public DateTimeOffset IssuedAt { get; private set; }
    public DateOnly TurnDate { get; private set; }
    public int CashId { get; private set; }
    public Cash Cash { get; private set; } = null!;
    public string AttentionTypeId { get; private set; } = null!;
    public AttentionType AttentionType { get; private set; } = null!;
    public int AssignedByUserId { get; private set; }
    public string Status { get; private set; } = TurnStatus.Pending;

    public static Turn Assign(TurnCode code, Cash cash, AttentionType attentionType, int gestorId, DateTimeOffset now)
    {
        cash.EnsureActive();
        if (!code.Value.StartsWith(attentionType.Id, StringComparison.Ordinal))
        {
            throw DomainException.Validation("turn.code.mismatch", "El código del turno no corresponde al tipo de atención.", "attentionTypeCode");
        }

        return new Turn
        {
            Code = code.Value,
            IssuedAt = now,
            TurnDate = DateOnly.FromDateTime(now.Date),
            CashId = cash.Id,
            Cash = cash,
            AttentionTypeId = attentionType.Id,
            AttentionType = attentionType,
            AssignedByUserId = gestorId,
            Status = TurnStatus.Pending,
        };
    }

    public void ReassignTo(Cash cash)
    {
        EnsurePending();
        cash.EnsureActive();
        CashId = cash.Id;
        Cash = cash;
    }

    public void EnsureCanBeDeleted() => EnsurePending();

    internal void MarkInAttention()
    {
        EnsurePending();
        Status = TurnStatus.InAttention;
    }

    internal void MarkFinished(bool attended)
    {
        if (Status != TurnStatus.InAttention)
        {
            throw DomainException.Conflict("turn.not_in_attention", "El turno no está en atención.");
        }

        Status = attended ? TurnStatus.Attended : TurnStatus.Cancelled;
    }

    private void EnsurePending()
    {
        if (Status != TurnStatus.Pending)
        {
            throw DomainException.Conflict("turn.not_pending", "Solo se pueden modificar o eliminar turnos pendientes.");
        }
    }
}
