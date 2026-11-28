namespace Viamatica.Domain.Common;

/// <summary>Entidad con identidad propia.</summary>
public abstract class Entity<TId>
    where TId : notnull
{
    public TId Id { get; protected set; } = default!;
}
