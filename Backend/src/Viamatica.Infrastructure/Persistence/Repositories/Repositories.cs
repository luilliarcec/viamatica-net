using Microsoft.EntityFrameworkCore;
using Viamatica.Domain.CashManagement;
using Viamatica.Domain.Common;
using Viamatica.Domain.Contracts;
using Viamatica.Domain.Customers;
using Viamatica.Domain.Identity;
using Viamatica.Infrastructure.Persistence.Configurations;

namespace Viamatica.Infrastructure.Persistence.Repositories;

/// <summary>Base de los repositorios: carga el agregado completo (<see cref="Query"/>) y lo agrega o elimina.</summary>
internal abstract class EfRepository<T>(AppDbContext db) : IRepository<T, int>
    where T : Entity<int>
{
    protected AppDbContext Db { get; } = db;

    protected virtual IQueryable<T> Query => Db.Set<T>();

    public virtual Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        Query.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public void Add(T aggregate) => Db.Set<T>().Add(aggregate);

    public void Remove(T aggregate) => Db.Set<T>().Remove(aggregate);
}

internal sealed class UserRepository(AppDbContext db) : EfRepository<User>(db), IUserRepository
{
    protected override IQueryable<User> Query => Db.Users.Include(u => u.Role);

    public Task<User?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default) =>
        Query.FirstOrDefaultAsync(u => u.Username == username, cancellationToken);

    public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        var index = Db.EmailIndex(email);
        return Query.FirstOrDefaultAsync(u => EF.Property<string>(u, UserConfiguration.EmailHash) == index, cancellationToken);
    }

    public Task<bool> UsernameExistsAsync(string username, CancellationToken cancellationToken = default) =>
        Db.Users.IgnoreQueryFilters().AnyAsync(u => u.Username == username, cancellationToken);

    public Task<bool> EmailExistsAsync(string email, int? excludingUserId, CancellationToken cancellationToken = default)
    {
        var index = Db.EmailIndex(email);
        return Db.Users.AnyAsync(u => EF.Property<string>(u, UserConfiguration.EmailHash) == index && u.Id != excludingUserId, cancellationToken);
    }

    public Task<bool> IdentificationExistsAsync(string identification, int? excludingUserId, CancellationToken cancellationToken = default)
    {
        var index = Db.IdentificationIndex(identification);
        return Db.Users.AnyAsync(u => EF.Property<string>(u, UserConfiguration.IdentificationHash) == index && u.Id != excludingUserId, cancellationToken);
    }
}

internal sealed class RoleRepository(AppDbContext db) : IRoleRepository
{
    public Task<Role?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        db.Roles.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public Task<Role?> GetByCodeAsync(string code, CancellationToken cancellationToken = default) =>
        db.Roles.FirstOrDefaultAsync(r => r.Code == code, cancellationToken);
}

internal sealed class UserSessionRepository(AppDbContext db) : IUserSessionRepository
{
    public Task<UserSession?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.UserSessions.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

    public async Task<IReadOnlyList<UserSession>> GetActiveByUserAsync(int userId, DateTimeOffset now, CancellationToken cancellationToken = default) =>
        await db.UserSessions.Where(s => s.UserId == userId && s.EndedAt == null && s.ExpiresAt > now).ToListAsync(cancellationToken);

    public Task<bool> HasActiveSessionAsync(int userId, DateTimeOffset now, CancellationToken cancellationToken = default) =>
        db.UserSessions.AnyAsync(s => s.UserId == userId && s.EndedAt == null && s.ExpiresAt > now, cancellationToken);

    public void Add(UserSession session) => db.UserSessions.Add(session);
}

internal sealed class PasswordResetTokenRepository(AppDbContext db) : IPasswordResetTokenRepository
{
    public Task<PasswordResetToken?> GetByHashAsync(string tokenHash, CancellationToken cancellationToken = default) =>
        db.PasswordResetTokens.FirstOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);

    public void Add(PasswordResetToken token) => db.PasswordResetTokens.Add(token);
}

internal sealed class ClientRepository(AppDbContext db) : EfRepository<Client>(db), IClientRepository
{
    public Task<Client?> GetByIdentificationAsync(string identification, CancellationToken cancellationToken = default) =>
        Query.FirstOrDefaultAsync(c => c.Identification == identification, cancellationToken);

    public Task<bool> IdentificationExistsAsync(string identification, CancellationToken cancellationToken = default) =>
        Db.Clients.IgnoreQueryFilters().AnyAsync(c => c.Identification == identification, cancellationToken);
}

internal sealed class CashRepository(AppDbContext db) : EfRepository<Cash>(db), ICashRepository
{
    protected override IQueryable<Cash> Query => Db.Cashes.Include(c => c.Assignments);

    public Task<Cash?> GetOpenedByUserAsync(int userId, CancellationToken cancellationToken = default) =>
        Query.FirstOrDefaultAsync(c => c.CurrentUserId == userId, cancellationToken);

    public async Task<IReadOnlyList<Cash>> GetAssignedToUserAsync(int userId, CancellationToken cancellationToken = default) =>
        await Query.Where(c => c.Assignments.Any(a => a.UserId == userId)).ToListAsync(cancellationToken);
}

internal sealed class TurnRepository(AppDbContext db) : EfRepository<Turn>(db), ITurnRepository;

internal sealed class AttentionRepository(AppDbContext db) : EfRepository<Attention>(db), IAttentionRepository
{
    protected override IQueryable<Attention> Query => Db.Attentions.Include(a => a.Turn);

    public Task<Attention?> GetInProgressByCashierAsync(int cashierId, CancellationToken cancellationToken = default) =>
        Query.FirstOrDefaultAsync(a => a.UserId == cashierId && a.StatusId == AttentionStatus.InProgress, cancellationToken);
}

internal sealed class AttentionTypeRepository(AppDbContext db) : IAttentionTypeRepository
{
    public Task<AttentionType?> GetByIdAsync(string code, CancellationToken cancellationToken = default) =>
        db.AttentionTypes.FirstOrDefaultAsync(t => t.Id == code, cancellationToken);
}

internal sealed class ServiceRepository(AppDbContext db) : EfRepository<Service>(db), IServiceRepository
{
    protected override IQueryable<Service> Query => Db.Services.Include(s => s.Devices);

    public Task<bool> NameExistsAsync(string name, int? excludingId, CancellationToken cancellationToken = default) =>
        Db.Services.AnyAsync(s => s.Name == name && s.Id != excludingId, cancellationToken);
}

internal sealed class PaymentMethodRepository(AppDbContext db) : EfRepository<PaymentMethod>(db), IPaymentMethodRepository;

internal sealed class ContractRepository(AppDbContext db) : EfRepository<Contract>(db), IContractRepository
{
    private static readonly string[] ActiveStatuses = [ContractStatus.Active, ContractStatus.Renewed];

    public Task<bool> HasActiveForClientAsync(int clientId, CancellationToken cancellationToken = default) =>
        Db.Contracts.AnyAsync(c => c.ClientId == clientId && ActiveStatuses.Contains(c.StatusId), cancellationToken);

    public Task<bool> HasActiveForClientAndServiceAsync(int clientId, int serviceId, CancellationToken cancellationToken = default) =>
        Db.Contracts.AnyAsync(c => c.ClientId == clientId && c.ServiceId == serviceId && ActiveStatuses.Contains(c.StatusId), cancellationToken);

    public Task<bool> HasActiveForServiceAsync(int serviceId, CancellationToken cancellationToken = default) =>
        Db.Contracts.AnyAsync(c => c.ServiceId == serviceId && ActiveStatuses.Contains(c.StatusId), cancellationToken);
}

internal sealed class PaymentRepository(AppDbContext db) : EfRepository<Payment>(db), IPaymentRepository;
