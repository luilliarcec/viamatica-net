using Viamatica.Application.Common;

namespace Viamatica.Application.CashManagement;

public sealed record CashDto(
    int Id,
    string Description,
    bool IsActive,
    bool IsOpen,
    UserSummaryDto? OpenedBy,
    DateTimeOffset? OpenedAt,
    IReadOnlyList<UserSummaryDto> AssignedUsers);

public sealed record CreateCashRequest(string Description);

public sealed record UpdateCashRequest(string Description, bool IsActive);

public sealed record AssignCashierRequest(int UserId);

public sealed record CashRefDto(int Id, string Description);

public sealed record TurnDto(
    int Id,
    string Code,
    DateTimeOffset CreatedAt,
    CashRefDto Cash,
    StatusDto AttentionType,
    StatusDto Status,
    UserSummaryDto AssignedBy);

public sealed record CreateTurnRequest(int CashId, string AttentionTypeCode);

public sealed record ReassignTurnRequest(int CashId);

public sealed record TurnFilter(int Page = 1, int PageSize = 10, int? CashId = null, DateOnly? Date = null, string? Status = null)
    : PageRequest(Page, PageSize);

public sealed record AttentionDto(
    int Id,
    TurnDto Turn,
    ClientRefDto Client,
    StatusDto AttentionType,
    StatusDto Status,
    UserSummaryDto Cashier,
    DateTimeOffset StartedAt,
    DateTimeOffset? FinishedAt,
    string? Notes);

public sealed record StartAttentionRequest(int TurnId, int ClientId);

public sealed record FinishAttentionRequest(bool Attended, string? Notes);

public sealed record AttentionFilter(int Page = 1, int PageSize = 10, DateOnly? Date = null)
    : PageRequest(Page, PageSize);

public interface ICashQueries
{
    Task<IReadOnlyList<CashDto>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CashDto>> GetAssignedToAsync(int userId, CancellationToken cancellationToken = default);

    Task<CashDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
}

public interface ITurnQueries
{
    Task<PagedResult<TurnDto>> GetPagedAsync(TurnFilter filter, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TurnDto>> GetPendingByCashAsync(int cashId, CancellationToken cancellationToken = default);

    Task<TurnDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
}

public interface IAttentionQueries
{
    Task<PagedResult<AttentionDto>> GetPagedAsync(AttentionFilter filter, int? cashierId, CancellationToken cancellationToken = default);

    Task<AttentionDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<AttentionDto?> GetInProgressAsync(int cashierId, CancellationToken cancellationToken = default);
}
