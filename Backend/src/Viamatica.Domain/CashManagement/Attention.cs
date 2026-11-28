using Viamatica.Domain.Common;

namespace Viamatica.Domain.CashManagement;

/// <summary>Atención de un turno por un cajero (tabla <c>attention</c>).</summary>
public sealed class Attention : AuditableEntity<int>
{
    public const int NotesMaxLength = 250;

    private Attention()
    {
    }

    public int TurnId { get; private set; }
    public Turn Turn { get; private set; } = null!;
    public int ClientId { get; private set; }
    public string AttentionTypeId { get; private set; } = null!;
    public int StatusId { get; private set; }
    public AttentionStatus Status { get; private set; } = null!;
    public int UserId { get; private set; }
    public DateTimeOffset StartedAt { get; private set; }
    public DateTimeOffset? FinishedAt { get; private set; }
    public string? Notes { get; private set; }

    public bool IsInProgress => StatusId == AttentionStatus.InProgress;

    /// <summary>Inicia la atención. El cajero debe tener abierta la caja del turno.</summary>
    public static Attention Start(Turn turn, Cash cash, int clientId, int cashierId, DateTimeOffset now)
    {
        if (turn.CashId != cash.Id)
        {
            throw DomainException.Conflict("attention.cash_mismatch", "El turno no pertenece a la caja indicada.");
        }

        cash.EnsureOpenedBy(cashierId);
        turn.MarkInAttention();

        return new Attention
        {
            TurnId = turn.Id,
            Turn = turn,
            ClientId = clientId,
            AttentionTypeId = turn.AttentionTypeId,
            StatusId = AttentionStatus.InProgress,
            UserId = cashierId,
            StartedAt = now,
        };
    }

    public void Finish(bool attended, string? notes, int cashierId, DateTimeOffset now)
    {
        if (UserId != cashierId)
        {
            throw DomainException.Forbidden("attention.not_owner", "La atención pertenece a otro cajero.");
        }

        if (!IsInProgress)
        {
            throw DomainException.Conflict("attention.finished", "La atención ya fue finalizada.");
        }

        if (notes is { Length: > NotesMaxLength })
        {
            throw DomainException.Validation("attention.notes.length", $"Las observaciones no pueden superar {NotesMaxLength} caracteres.", "notes");
        }

        Turn.MarkFinished(attended);
        StatusId = attended ? AttentionStatus.Attended : AttentionStatus.Cancelled;
        FinishedAt = now;
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
    }
}
