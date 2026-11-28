using Viamatica.Domain.Common;

namespace Viamatica.Domain.CashManagement;

public interface ICashRepository : IRepository<Cash, int>
{
    Task<Cash?> GetOpenedByUserAsync(int userId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Cash>> GetAssignedToUserAsync(int userId, CancellationToken cancellationToken = default);
}

public interface ITurnRepository : IRepository<Turn, int>;

public interface IAttentionRepository : IRepository<Attention, int>
{
    Task<Attention?> GetInProgressByCashierAsync(int cashierId, CancellationToken cancellationToken = default);
}

public interface IAttentionTypeRepository
{
    Task<AttentionType?> GetByIdAsync(string code, CancellationToken cancellationToken = default);
}

/// <summary>Genera el siguiente código de turno del día para un tipo de atención, sin duplicados.</summary>
public interface ITurnCodeGenerator
{
    Task<TurnCode> NextAsync(string attentionTypeCode, DateOnly turnDate, CancellationToken cancellationToken = default);
}
