namespace Viamatica.Domain.Common;

/// <summary>Repositorio de un agregado: solo lo necesario para cargarlo y persistirlo.</summary>
public interface IRepository<TAggregate, in TId>
    where TAggregate : Entity<TId>
    where TId : notnull
{
    Task<TAggregate?> GetByIdAsync(TId id, CancellationToken cancellationToken = default);

    void Add(TAggregate aggregate);

    /// <summary>Elimina el agregado. La persistencia lo convierte en eliminación lógica.</summary>
    void Remove(TAggregate aggregate);
}
