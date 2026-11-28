using Microsoft.EntityFrameworkCore;
using Viamatica.Application.Common;
using Viamatica.Application.Identity;
using Viamatica.Domain.Identity;

namespace Viamatica.Infrastructure.Persistence.Queries;

internal sealed class UserQueries(AppDbContext db) : IUserQueries
{
    public Task<PagedResult<UserDto>> GetPagedAsync(UserFilter filter, int? createdBy, CancellationToken cancellationToken = default)
    {
        var query = ManageableUsers();
        if (createdBy is int creator)
        {
            query = query.Where(u => u.CreatedBy == creator);
        }

        if (filter.RoleId is int roleId)
        {
            query = query.Where(u => u.RoleId == roleId);
        }

        if (!string.IsNullOrWhiteSpace(filter.Status))
        {
            query = query.Where(u => u.StatusId == filter.Status);
        }

        if (filter.SearchTerm is string term)
        {
            query = query.Where(u => u.Username.Contains(term) || u.FirstName.Contains(term) || u.LastName.Contains(term));
        }

        return Project(query.OrderBy(u => u.Username)).ToPagedAsync(filter, cancellationToken);
    }

    public Task<UserDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        Project(db.Users.AsNoTracking().Where(u => u.Id == id)).FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<UserDto>> GetPendingApprovalAsync(int? createdBy, CancellationToken cancellationToken = default) =>
        await Project(ManageableUsers()
                .Where(u => u.StatusId == UserStatus.PendingApproval && (createdBy == null || u.CreatedBy == createdBy))
                .OrderBy(u => u.CreatedAt))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<UserDto>> GetActiveCashiersAsync(CancellationToken cancellationToken = default) =>
        await Project(ManageableUsers()
                .Where(u => u.Role.Code == RoleCodes.Cajero && u.StatusId == UserStatus.Active)
                .OrderBy(u => u.Username))
            .ToListAsync(cancellationToken);

    public Task<ProfileDto?> GetProfileAsync(int id, CancellationToken cancellationToken = default) =>
        db.Users.AsNoTracking()
            .Where(u => u.Id == id)
            .Select(u => new ProfileDto(
                u.Id,
                u.Username,
                u.FirstName,
                u.LastName,
                u.Email,
                u.Identification,
                new RoleDto(u.Role.Id, u.Role.Code, u.Role.Name),
                new StatusDto(u.Status.Id, u.Status.Description),
                u.CreatedAt,
                u.LastLoginAt))
            .FirstOrDefaultAsync(cancellationToken);

    /// <summary>Gestores y cajeros: los administradores no se gestionan desde la API.</summary>
    private IQueryable<User> ManageableUsers() => db.Users.AsNoTracking().Where(u => u.Role.Code != RoleCodes.Admin);

    private IQueryable<UserDto> Project(IQueryable<User> users) =>
        users.Select(u => new UserDto(
            u.Id,
            u.Username,
            u.FirstName,
            u.LastName,
            u.FirstName + " " + u.LastName,
            u.Email,
            u.Identification,
            new RoleDto(u.Role.Id, u.Role.Code, u.Role.Name),
            new StatusDto(u.Status.Id, u.Status.Description),
            u.CreatedAt,
            db.Users.IgnoreQueryFilters().Where(c => c.Id == u.CreatedBy)
                .Select(c => new UserSummaryDto(c.Id, c.Username, c.FirstName + " " + c.LastName)).FirstOrDefault(),
            db.Users.IgnoreQueryFilters().Where(a => a.Id == u.ApprovedBy)
                .Select(a => new UserSummaryDto(a.Id, a.Username, a.FirstName + " " + a.LastName)).FirstOrDefault(),
            u.ApprovedAt,
            u.LastLoginAt));
}

internal sealed class CatalogQueries(AppDbContext db) : ICatalogQueries
{
    public async Task<IReadOnlyList<MenuItemDto>> GetMenuAsync(string roleCode, CancellationToken cancellationToken = default) =>
        await db.MenuItems.AsNoTracking()
            .Where(m => m.IsActive && m.Roles.Any(rm => db.Roles.Any(r => r.Id == rm.RoleId && r.Code == roleCode)))
            .OrderBy(m => m.DisplayOrder)
            .Select(m => new MenuItemDto(m.Id, m.Title, m.Icon, m.Route, m.DisplayOrder))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<RoleDto>> GetRolesAsync(CancellationToken cancellationToken = default) =>
        await db.Roles.AsNoTracking().OrderBy(r => r.Id).Select(r => new RoleDto(r.Id, r.Code, r.Name)).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<StatusDto>> GetUserStatusesAsync(CancellationToken cancellationToken = default) =>
        await db.UserStatuses.AsNoTracking().OrderBy(s => s.Description).Select(s => new StatusDto(s.Id, s.Description)).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<StatusDto>> GetAttentionTypesAsync(CancellationToken cancellationToken = default) =>
        await db.AttentionTypes.AsNoTracking().OrderBy(t => t.Id).Select(t => new StatusDto(t.Id, t.Description)).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<StatusDto>> GetAttentionStatusesAsync(CancellationToken cancellationToken = default)
    {
        var statuses = await db.AttentionStatuses.AsNoTracking().OrderBy(s => s.Id).ToListAsync(cancellationToken);
        return statuses.Select(s => new StatusDto(s.Id.ToString(System.Globalization.CultureInfo.InvariantCulture), s.Description)).ToList();
    }

    public async Task<IReadOnlyList<StatusDto>> GetContractStatusesAsync(CancellationToken cancellationToken = default) =>
        await db.ContractStatuses.AsNoTracking().OrderBy(s => s.Id).Select(s => new StatusDto(s.Id, s.Description)).ToListAsync(cancellationToken);
}
