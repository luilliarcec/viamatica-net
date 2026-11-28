namespace Viamatica.Domain.Common;

/// <summary>Entidad que registra quién y cuándo la creó y modificó.</summary>
public interface IAuditable
{
    DateTimeOffset CreatedAt { get; }
    int? CreatedBy { get; }
    DateTimeOffset? UpdatedAt { get; }
    int? UpdatedBy { get; }

    void MarkCreated(int? userId, DateTimeOffset now);
    void MarkUpdated(int? userId, DateTimeOffset now);
}
