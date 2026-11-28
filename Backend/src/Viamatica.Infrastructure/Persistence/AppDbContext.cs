using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Viamatica.Domain.CashManagement;
using Viamatica.Domain.Common;
using Viamatica.Domain.Contracts;
using Viamatica.Domain.Customers;
using Viamatica.Domain.Identity;
using Viamatica.Infrastructure.Persistence.Configurations;
using Viamatica.Infrastructure.Security;

namespace Viamatica.Infrastructure.Persistence;

/// <summary>
/// Contexto de EF Core y unidad de trabajo. Mapea el esquema del enunciado (nombres de tabla y columnas en minúsculas),
/// cifra el correo y la identificación de los usuarios, calcula sus índices de búsqueda y oculta lo eliminado lógicamente.
/// </summary>
public sealed class AppDbContext(
    DbContextOptions<AppDbContext> options,
    IFieldEncryptor encryptor,
    IBlindIndexer blindIndexer) : DbContext(options), IUnitOfWork
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<UserStatus> UserStatuses => Set<UserStatus>();
    public DbSet<UserSession> UserSessions => Set<UserSession>();
    public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();
    public DbSet<MenuItem> MenuItems => Set<MenuItem>();
    public DbSet<RoleMenu> RoleMenus => Set<RoleMenu>();
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<Cash> Cashes => Set<Cash>();
    public DbSet<UserCash> UserCashes => Set<UserCash>();
    public DbSet<Turn> Turns => Set<Turn>();
    public DbSet<Attention> Attentions => Set<Attention>();
    public DbSet<AttentionType> AttentionTypes => Set<AttentionType>();
    public DbSet<AttentionStatus> AttentionStatuses => Set<AttentionStatus>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<Device> Devices => Set<Device>();
    public DbSet<PaymentMethod> PaymentMethods => Set<PaymentMethod>();
    public DbSet<ContractStatus> ContractStatuses => Set<ContractStatus>();
    public DbSet<Contract> Contracts => Set<Contract>();
    public DbSet<Payment> Payments => Set<Payment>();
    internal DbSet<TurnSequence> TurnSequences => Set<TurnSequence>();

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        ApplyBlindIndexes();
        return base.SaveChangesAsync(cancellationToken);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ApplyBlindIndexes();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    /// <summary>Índice de búsqueda del correo de un usuario (para consultas por igualdad).</summary>
    internal string EmailIndex(string email) => blindIndexer.Compute(email);

    internal string IdentificationIndex(string identification) => blindIndexer.Compute(identification);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        var encrypted = new ValueConverter<string, string>(v => encryptor.Encrypt(v), v => encryptor.Decrypt(v));
        modelBuilder.Entity<User>(user =>
        {
            user.Property(u => u.Email).HasConversion(encrypted);
            user.Property(u => u.Identification).HasConversion(encrypted);
        });

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            ApplySoftDeleteFilter(modelBuilder, entityType);
            ApplyLowercaseColumnNames(entityType);
            foreach (var foreignKey in entityType.GetForeignKeys().Where(fk => fk.DeleteBehavior == DeleteBehavior.Cascade))
            {
                // Las eliminaciones son lógicas: nunca hay borrado en cascada en la base.
                foreignKey.DeleteBehavior = DeleteBehavior.Restrict;
            }
        }
    }

    private static void ApplySoftDeleteFilter(ModelBuilder modelBuilder, IMutableEntityType entityType)
    {
        if (!typeof(ISoftDeletable).IsAssignableFrom(entityType.ClrType))
        {
            return;
        }

        var parameter = Expression.Parameter(entityType.ClrType, "e");
        var filter = Expression.Lambda(Expression.Not(Expression.Property(parameter, nameof(ISoftDeletable.IsDeleted))), parameter);
        modelBuilder.Entity(entityType.ClrType).HasQueryFilter(filter);
    }

    private static void ApplyLowercaseColumnNames(IMutableEntityType entityType)
    {
        foreach (var property in entityType.GetProperties())
        {
            if (property.FindAnnotation(Microsoft.EntityFrameworkCore.Metadata.RelationalAnnotationNames.ColumnName) is null)
            {
                property.SetColumnName(property.Name.ToLowerInvariant());
            }
        }
    }

    private void ApplyBlindIndexes()
    {
        foreach (var entry in ChangeTracker.Entries<User>().Where(e => e.State is EntityState.Added or EntityState.Modified))
        {
            entry.Property(UserConfiguration.EmailHash).CurrentValue = blindIndexer.Compute(entry.Entity.Email);
            entry.Property(UserConfiguration.IdentificationHash).CurrentValue = blindIndexer.Compute(entry.Entity.Identification);
        }
    }
}

/// <summary>Secuencia diaria de turnos por tipo de atención (tabla <c>turnsequence</c>), usada por el stored procedure.</summary>
internal sealed class TurnSequence
{
    public string AttentionTypeId { get; set; } = string.Empty;
    public DateOnly TurnDate { get; set; }
    public int LastNumber { get; set; }
}
