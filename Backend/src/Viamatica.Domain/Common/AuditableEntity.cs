namespace Viamatica.Domain.Common;

/// <summary>Base de las entidades persistentes: auditoría y eliminación lógica.</summary>
public abstract class AuditableEntity<TId> : Entity<TId>, IAuditable, ISoftDeletable
    where TId : notnull
{
    public DateTimeOffset CreatedAt { get; private set; }
    public int? CreatedBy { get; protected set; }
    public DateTimeOffset? UpdatedAt { get; private set; }
    public int? UpdatedBy { get; private set; }
    public bool IsDeleted { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }
    public int? DeletedBy { get; private set; }

    public void MarkCreated(int? userId, DateTimeOffset now)
    {
        CreatedAt = now;
        CreatedBy ??= userId;
    }

    public void MarkUpdated(int? userId, DateTimeOffset now)
    {
        UpdatedAt = now;
        UpdatedBy = userId;
    }

    public void MarkDeleted(int? userId, DateTimeOffset now)
    {
        IsDeleted = true;
        DeletedAt = now;
        DeletedBy = userId;
        MarkUpdated(userId, now);
    }
}
