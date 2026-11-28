namespace Viamatica.Domain.Common;

/// <summary>Entidad que nunca se borra físicamente: se marca como eliminada.</summary>
public interface ISoftDeletable
{
    bool IsDeleted { get; }
    DateTimeOffset? DeletedAt { get; }
    int? DeletedBy { get; }

    void MarkDeleted(int? userId, DateTimeOffset now);
}
