using Viamatica.Application.Common;

namespace Viamatica.Application.Identity;

/// <summary>Consultas de lectura de usuarios (proyecciones, sin cargar agregados).</summary>
public interface IUserQueries
{
    Task<PagedResult<UserDto>> GetPagedAsync(UserFilter filter, int? createdBy, CancellationToken cancellationToken = default);

    Task<UserDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<UserDto>> GetPendingApprovalAsync(int? createdBy, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<UserDto>> GetActiveCashiersAsync(CancellationToken cancellationToken = default);

    Task<ProfileDto?> GetProfileAsync(int id, CancellationToken cancellationToken = default);
}

/// <summary>Menú por rol y catálogos.</summary>
public interface ICatalogQueries
{
    Task<IReadOnlyList<MenuItemDto>> GetMenuAsync(string roleCode, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RoleDto>> GetRolesAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StatusDto>> GetUserStatusesAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StatusDto>> GetAttentionTypesAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StatusDto>> GetAttentionStatusesAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StatusDto>> GetContractStatusesAsync(CancellationToken cancellationToken = default);
}
