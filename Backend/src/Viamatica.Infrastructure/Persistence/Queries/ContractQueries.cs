using Microsoft.EntityFrameworkCore;
using Viamatica.Application.Common;
using Viamatica.Application.Contracts;
using Viamatica.Domain.Contracts;

namespace Viamatica.Infrastructure.Persistence.Queries;

internal sealed class ServiceCatalogQueries(AppDbContext db) : IServiceCatalogQueries
{
    public async Task<IReadOnlyList<ServiceDto>> GetServicesAsync(CancellationToken cancellationToken = default) =>
        await Project(db.Services.AsNoTracking().OrderBy(s => s.SpeedMbps)).ToListAsync(cancellationToken);

    public Task<ServiceDto?> GetServiceAsync(int id, CancellationToken cancellationToken = default) =>
        Project(db.Services.AsNoTracking().Where(s => s.Id == id)).FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<PaymentMethodDto>> GetPaymentMethodsAsync(CancellationToken cancellationToken = default) =>
        await db.PaymentMethods.AsNoTracking().OrderBy(p => p.Id).Select(p => new PaymentMethodDto(p.Id, p.Description)).ToListAsync(cancellationToken);

    private static IQueryable<ServiceDto> Project(IQueryable<Service> services) =>
        services.Select(s => new ServiceDto(
            s.Id,
            s.Name,
            s.Description,
            s.SpeedMbps,
            s.Price,
            s.Devices.OrderBy(d => d.Name).Select(d => d.Name).ToList()));
}

internal sealed class ContractQueries(AppDbContext db) : IContractQueries
{
    public Task<PagedResult<ContractDto>> GetPagedAsync(ContractFilter filter, CancellationToken cancellationToken = default)
    {
        var query = db.Contracts.AsNoTracking();
        if (filter.ClientId is int clientId)
        {
            query = query.Where(c => c.ClientId == clientId);
        }

        if (!string.IsNullOrWhiteSpace(filter.Status))
        {
            query = query.Where(c => c.StatusId == filter.Status);
        }

        return Project(query.OrderByDescending(c => c.StartDate).ThenByDescending(c => c.Id)).ToPagedAsync(filter, cancellationToken);
    }

    public Task<ContractDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        Project(db.Contracts.AsNoTracking().Where(c => c.Id == id)).FirstOrDefaultAsync(cancellationToken);

    private IQueryable<ContractDto> Project(IQueryable<Contract> contracts) =>
        contracts.Select(c => new ContractDto(
            c.Id,
            db.Clients.IgnoreQueryFilters().Where(x => x.Id == c.ClientId)
                .Select(x => new ClientRefDto(x.Id, x.FirstName + " " + x.LastName, x.Identification)).FirstOrDefault()!,
            db.Services.IgnoreQueryFilters().Where(s => s.Id == c.ServiceId)
                .Select(s => new ServiceRefDto(s.Id, s.Name, s.SpeedMbps, s.Price)).FirstOrDefault()!,
            db.PaymentMethods.IgnoreQueryFilters().Where(p => p.Id == c.PaymentMethodId)
                .Select(p => new PaymentMethodDto(p.Id, p.Description)).FirstOrDefault()!,
            db.ContractStatuses.Where(s => s.Id == c.StatusId)
                .Select(s => new StatusDto(s.Id, s.Description)).FirstOrDefault()!,
            c.StartDate,
            c.EndDate,
            c.PreviousContractId));
}

internal sealed class PaymentQueries(AppDbContext db) : IPaymentQueries
{
    public Task<PagedResult<PaymentDto>> GetPagedAsync(PaymentFilter filter, CancellationToken cancellationToken = default)
    {
        var query = db.Payments.AsNoTracking();
        if (filter.ClientId is int clientId)
        {
            query = query.Where(p => p.ClientId == clientId);
        }

        if (filter.ContractId is int contractId)
        {
            query = query.Where(p => p.ContractId == contractId);
        }

        return Project(query.OrderByDescending(p => p.PaymentDate)).ToPagedAsync(filter, cancellationToken);
    }

    public Task<PaymentDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        Project(db.Payments.AsNoTracking().Where(p => p.Id == id)).FirstOrDefaultAsync(cancellationToken);

    private IQueryable<PaymentDto> Project(IQueryable<Payment> payments) =>
        from p in payments
        join c in db.Contracts.IgnoreQueryFilters() on p.ContractId equals c.Id
        join s in db.Services.IgnoreQueryFilters() on c.ServiceId equals s.Id
        join cl in db.Clients.IgnoreQueryFilters() on p.ClientId equals cl.Id
        join m in db.PaymentMethods.IgnoreQueryFilters() on p.PaymentMethodId equals m.Id
        join u in db.Users.IgnoreQueryFilters() on p.UserId equals u.Id
        select new PaymentDto(
            p.Id,
            p.PaymentDate,
            p.Amount,
            p.Reference,
            p.ContractId,
            new ClientRefDto(cl.Id, cl.FirstName + " " + cl.LastName, cl.Identification),
            s.Name,
            new PaymentMethodDto(m.Id, m.Description),
            new UserSummaryDto(u.Id, u.Username, u.FirstName + " " + u.LastName));
}
