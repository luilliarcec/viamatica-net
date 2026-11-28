using Viamatica.Application.Common;

namespace Viamatica.Application.Contracts;

public sealed record ServiceDto(int Id, string Name, string Description, int SpeedMbps, decimal Price, IReadOnlyList<string> Devices);

public sealed record ServiceRequest(string Name, string Description, int SpeedMbps, decimal Price, IReadOnlyList<string>? Devices);

public sealed record PaymentMethodDto(int Id, string Description);

public sealed record PaymentMethodRequest(string Description);

public sealed record ServiceRefDto(int Id, string Name, int SpeedMbps, decimal Price);

public sealed record ContractDto(
    int Id,
    ClientRefDto Client,
    ServiceRefDto Service,
    PaymentMethodDto PaymentMethod,
    StatusDto Status,
    DateTimeOffset StartDate,
    DateTimeOffset EndDate,
    int? PreviousContractId);

public sealed record CreateContractRequest(int ClientId, int ServiceId, int PaymentMethodId);

public sealed record ChangeServiceRequest(int ServiceId);

public sealed record ChangePaymentMethodRequest(int PaymentMethodId);

public sealed record ContractFilter(int Page = 1, int PageSize = 10, int? ClientId = null, string? Status = null)
    : PageRequest(Page, PageSize);

public sealed record PaymentDto(
    int Id,
    DateTimeOffset PaymentDate,
    decimal Amount,
    string? Reference,
    int ContractId,
    ClientRefDto Client,
    string ServiceName,
    PaymentMethodDto PaymentMethod,
    UserSummaryDto Cashier);

public sealed record RegisterPaymentRequest(int ContractId, decimal Amount, int? PaymentMethodId, string? Reference);

public sealed record PaymentFilter(int Page = 1, int PageSize = 10, int? ClientId = null, int? ContractId = null)
    : PageRequest(Page, PageSize);

public interface IServiceCatalogQueries
{
    Task<IReadOnlyList<ServiceDto>> GetServicesAsync(CancellationToken cancellationToken = default);

    Task<ServiceDto?> GetServiceAsync(int id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PaymentMethodDto>> GetPaymentMethodsAsync(CancellationToken cancellationToken = default);
}

public interface IContractQueries
{
    Task<PagedResult<ContractDto>> GetPagedAsync(ContractFilter filter, CancellationToken cancellationToken = default);

    Task<ContractDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
}

public interface IPaymentQueries
{
    Task<PagedResult<PaymentDto>> GetPagedAsync(PaymentFilter filter, CancellationToken cancellationToken = default);

    Task<PaymentDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
}
