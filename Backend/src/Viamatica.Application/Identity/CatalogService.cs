using Viamatica.Application.Abstractions;
using Viamatica.Application.Common;

namespace Viamatica.Application.Identity;

/// <summary>Menú del usuario autenticado (desde la base de datos, según su rol) y catálogos.</summary>
public sealed class CatalogService(ICatalogQueries queries, ICurrentUser currentUser)
{
    public Task<IReadOnlyList<MenuItemDto>> GetMenuAsync(CancellationToken cancellationToken = default) =>
        queries.GetMenuAsync(currentUser.RoleCode, cancellationToken);

    public Task<IReadOnlyList<RoleDto>> GetRolesAsync(CancellationToken cancellationToken = default) =>
        queries.GetRolesAsync(cancellationToken);

    public Task<IReadOnlyList<StatusDto>> GetUserStatusesAsync(CancellationToken cancellationToken = default) =>
        queries.GetUserStatusesAsync(cancellationToken);

    public Task<IReadOnlyList<StatusDto>> GetAttentionTypesAsync(CancellationToken cancellationToken = default) =>
        queries.GetAttentionTypesAsync(cancellationToken);

    public Task<IReadOnlyList<StatusDto>> GetAttentionStatusesAsync(CancellationToken cancellationToken = default) =>
        queries.GetAttentionStatusesAsync(cancellationToken);

    public Task<IReadOnlyList<StatusDto>> GetContractStatusesAsync(CancellationToken cancellationToken = default) =>
        queries.GetContractStatusesAsync(cancellationToken);
}
