using Viamatica.Domain.Common;

namespace Viamatica.Domain.Customers;

public interface IClientRepository : IRepository<Client, int>
{
    Task<Client?> GetByIdentificationAsync(string identification, CancellationToken cancellationToken = default);

    /// <summary>Incluye clientes eliminados: la identificación nunca se reutiliza.</summary>
    Task<bool> IdentificationExistsAsync(string identification, CancellationToken cancellationToken = default);
}
