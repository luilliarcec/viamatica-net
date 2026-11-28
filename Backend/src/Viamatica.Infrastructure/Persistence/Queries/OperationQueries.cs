using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Viamatica.Application.CashManagement;
using Viamatica.Application.Common;
using Viamatica.Application.Customers;
using Viamatica.Domain.CashManagement;
using Viamatica.Domain.Customers;

namespace Viamatica.Infrastructure.Persistence.Queries;

internal sealed class ClientQueries(AppDbContext db) : IClientQueries
{
    public Task<PagedResult<ClientDto>> GetPagedAsync(ClientFilter filter, CancellationToken cancellationToken = default)
    {
        var query = db.Clients.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(filter.Status))
        {
            query = query.Where(c => c.Status == filter.Status);
        }

        if (filter.SearchTerm is string term)
        {
            query = query.Where(c => c.FirstName.Contains(term) || c.LastName.Contains(term) || c.Identification.Contains(term) || c.Email.Contains(term));
        }

        return query.OrderBy(c => c.LastName).ThenBy(c => c.FirstName)
            .Select(c => new ClientDto(
                c.Id,
                c.FirstName,
                c.LastName,
                c.FirstName + " " + c.LastName,
                c.Identification,
                c.Email,
                c.PhoneNumber,
                c.Address,
                c.ReferenceAddress,
                new StatusDto(c.Status, ClientStatus.Describe(c.Status)),
                c.CreatedAt))
            .ToPagedAsync(filter, cancellationToken);
    }
}

internal sealed class CashQueries(AppDbContext db) : ICashQueries
{
    public async Task<IReadOnlyList<CashDto>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await Project(db.Cashes.AsNoTracking().OrderBy(c => c.Id)).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<CashDto>> GetAssignedToAsync(int userId, CancellationToken cancellationToken = default) =>
        await Project(db.Cashes.AsNoTracking().Where(c => c.Assignments.Any(a => a.UserId == userId)).OrderBy(c => c.Id)).ToListAsync(cancellationToken);

    public Task<CashDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        Project(db.Cashes.AsNoTracking().Where(c => c.Id == id)).FirstOrDefaultAsync(cancellationToken);

    private IQueryable<CashDto> Project(IQueryable<Cash> cashes) =>
        cashes.Select(c => new CashDto(
            c.Id,
            c.Description,
            c.IsActive,
            c.CurrentUserId != null,
            db.Users.IgnoreQueryFilters().Where(u => u.Id == c.CurrentUserId)
                .Select(u => new UserSummaryDto(u.Id, u.Username, u.FirstName + " " + u.LastName)).FirstOrDefault(),
            c.OpenedAt,
            c.Assignments.OrderBy(a => a.User.Username)
                .Select(a => new UserSummaryDto(a.User.Id, a.User.Username, a.User.FirstName + " " + a.User.LastName)).ToList()));
}

internal sealed class TurnQueries(AppDbContext db) : ITurnQueries
{
    public Task<PagedResult<TurnDto>> GetPagedAsync(TurnFilter filter, CancellationToken cancellationToken = default)
    {
        var query = db.Turns.AsNoTracking();
        if (filter.CashId is int cashId)
        {
            query = query.Where(t => t.CashId == cashId);
        }

        if (filter.Date is DateOnly date)
        {
            query = query.Where(t => t.TurnDate == date);
        }

        if (!string.IsNullOrWhiteSpace(filter.Status))
        {
            query = query.Where(t => t.Status == filter.Status);
        }

        return Project(query.OrderByDescending(t => t.IssuedAt)).ToPagedAsync(filter, cancellationToken);
    }

    public async Task<IReadOnlyList<TurnDto>> GetPendingByCashAsync(int cashId, CancellationToken cancellationToken = default) =>
        await Project(db.Turns.AsNoTracking().Where(t => t.CashId == cashId && t.Status == TurnStatus.Pending).OrderBy(t => t.IssuedAt))
            .ToListAsync(cancellationToken);

    public Task<TurnDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        Project(db.Turns.AsNoTracking().Where(t => t.Id == id)).FirstOrDefaultAsync(cancellationToken);

    private IQueryable<TurnDto> Project(IQueryable<Turn> turns) =>
        turns.Select(t => new TurnDto(
            t.Id,
            t.Code,
            t.IssuedAt,
            new CashRefDto(t.Cash.Id, t.Cash.Description),
            new StatusDto(t.AttentionType.Id, t.AttentionType.Description),
            new StatusDto(t.Status, TurnStatus.Describe(t.Status)),
            db.Users.IgnoreQueryFilters().Where(u => u.Id == t.AssignedByUserId)
                .Select(u => new UserSummaryDto(u.Id, u.Username, u.FirstName + " " + u.LastName)).FirstOrDefault()!));
}

internal sealed class AttentionQueries(AppDbContext db) : IAttentionQueries
{
    public Task<PagedResult<AttentionDto>> GetPagedAsync(AttentionFilter filter, int? cashierId, CancellationToken cancellationToken = default)
    {
        var query = db.Attentions.AsNoTracking();
        if (cashierId is int cashier)
        {
            query = query.Where(a => a.UserId == cashier);
        }

        if (filter.Date is DateOnly date)
        {
            query = query.Where(a => a.Turn.TurnDate == date);
        }

        return Project(query.OrderByDescending(a => a.StartedAt)).ToPagedAsync(filter, cancellationToken);
    }

    public Task<AttentionDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        Project(db.Attentions.AsNoTracking().Where(a => a.Id == id)).FirstOrDefaultAsync(cancellationToken);

    public Task<AttentionDto?> GetInProgressAsync(int cashierId, CancellationToken cancellationToken = default) =>
        Project(db.Attentions.AsNoTracking().Where(a => a.UserId == cashierId && a.StatusId == AttentionStatus.InProgress))
            .FirstOrDefaultAsync(cancellationToken);

    private IQueryable<AttentionDto> Project(IQueryable<Attention> attentions) =>
        attentions.Select(a => new AttentionDto(
            a.Id,
            new TurnDto(
                a.Turn.Id,
                a.Turn.Code,
                a.Turn.IssuedAt,
                new CashRefDto(a.Turn.Cash.Id, a.Turn.Cash.Description),
                new StatusDto(a.Turn.AttentionType.Id, a.Turn.AttentionType.Description),
                new StatusDto(a.Turn.Status, TurnStatus.Describe(a.Turn.Status)),
                db.Users.IgnoreQueryFilters().Where(u => u.Id == a.Turn.AssignedByUserId)
                    .Select(u => new UserSummaryDto(u.Id, u.Username, u.FirstName + " " + u.LastName)).FirstOrDefault()!),
            db.Clients.IgnoreQueryFilters().Where(c => c.Id == a.ClientId)
                .Select(c => new ClientRefDto(c.Id, c.FirstName + " " + c.LastName, c.Identification)).FirstOrDefault()!,
            new StatusDto(a.Turn.AttentionType.Id, a.Turn.AttentionType.Description),
            new StatusDto(a.StatusId.ToString(CultureInfo.InvariantCulture), a.Status.Description),
            db.Users.IgnoreQueryFilters().Where(u => u.Id == a.UserId)
                .Select(u => new UserSummaryDto(u.Id, u.Username, u.FirstName + " " + u.LastName)).FirstOrDefault()!,
            a.StartedAt,
            a.FinishedAt,
            a.Notes));
}
