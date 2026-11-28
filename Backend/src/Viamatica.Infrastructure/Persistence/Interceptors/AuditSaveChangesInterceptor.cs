using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;
using Viamatica.Application.Abstractions;
using Viamatica.Domain.Common;
using Viamatica.Domain.Identity;
using Viamatica.Infrastructure.Logging;
using Viamatica.Infrastructure.Persistence.Configurations;

namespace Viamatica.Infrastructure.Persistence.Interceptors;

/// <summary>
/// Antes de guardar: llena los campos de auditoría y convierte cada eliminación en eliminación lógica.
/// Después de guardar: escribe en el log de auditoría (<c>LogCategory = Audit</c>) cada alta, cambio y baja
/// con los campos modificados, ocultando los datos sensibles.
/// </summary>
public sealed class AuditSaveChangesInterceptor(
    ICurrentUser currentUser,
    IClock clock,
    ILogger<AuditSaveChangesInterceptor> logger) : SaveChangesInterceptor
{
    private const string Masked = "***";

    private static readonly HashSet<string> AuditFields = new(StringComparer.Ordinal)
    {
        nameof(IAuditable.CreatedAt), nameof(IAuditable.CreatedBy), nameof(IAuditable.UpdatedAt), nameof(IAuditable.UpdatedBy),
        nameof(ISoftDeletable.DeletedAt), nameof(ISoftDeletable.DeletedBy), "RowVersion",
    };

    private static readonly HashSet<string> SensitiveFields = new(StringComparer.Ordinal)
    {
        nameof(User.PasswordHash), UserConfiguration.EmailHash, UserConfiguration.IdentificationHash, nameof(PasswordResetToken.TokenHash),
    };

    private static readonly HashSet<string> SensitiveUserFields = new(StringComparer.Ordinal) { nameof(User.Email), nameof(User.Identification) };

    private static readonly HashSet<Type> NotAudited = [typeof(UserSession), typeof(PasswordResetToken)];

    private List<PendingAudit> _pending = [];

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Prepare(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Prepare(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        Flush();
        return base.SavedChanges(eventData, result);
    }

    public override ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
    {
        Flush();
        return base.SavedChangesAsync(eventData, result, cancellationToken);
    }

    public override void SaveChangesFailed(DbContextErrorEventData eventData)
    {
        _pending = [];
        base.SaveChangesFailed(eventData);
    }

    public override Task SaveChangesFailedAsync(DbContextErrorEventData eventData, CancellationToken cancellationToken = default)
    {
        _pending = [];
        return base.SaveChangesFailedAsync(eventData, cancellationToken);
    }

    private void Prepare(DbContext? context)
    {
        _pending = [];
        if (context is null)
        {
            return;
        }

        var userId = currentUser.IsAuthenticated ? currentUser.Id : (int?)null;
        var now = clock.Now;

        foreach (var entry in context.ChangeTracker.Entries().ToList())
        {
            var operation = Stamp(entry, userId, now);
            if (operation is not null && !NotAudited.Contains(entry.Entity.GetType()))
            {
                _pending.Add(new PendingAudit(entry, operation, Changes(entry, operation), userId));
            }
        }
    }

    private static string? Stamp(EntityEntry entry, int? userId, DateTimeOffset now)
    {
        switch (entry.State)
        {
            case EntityState.Deleted when entry.Entity is ISoftDeletable softDeletable:
                entry.State = EntityState.Modified;
                softDeletable.MarkDeleted(userId, now);
                return "Deleted";
            case EntityState.Added:
                (entry.Entity as IAuditable)?.MarkCreated(userId, now);
                return "Created";
            case EntityState.Modified:
                (entry.Entity as IAuditable)?.MarkUpdated(userId, now);
                return "Updated";
            default:
                return null;
        }
    }

    private static List<FieldChange> Changes(EntityEntry entry, string operation)
    {
        if (operation == "Deleted")
        {
            return [];
        }

        return entry.Properties
            .Where(p => !p.Metadata.IsPrimaryKey() && !AuditFields.Contains(p.Metadata.Name))
            .Where(p => operation == "Created" || (p.IsModified && !Equals(p.OriginalValue, p.CurrentValue)))
            .Select(p => new FieldChange(
                p.Metadata.Name,
                operation == "Created" ? null : Display(entry, p.Metadata.Name, p.OriginalValue),
                Display(entry, p.Metadata.Name, p.CurrentValue)))
            .ToList();
    }

    private static object? Display(EntityEntry entry, string property, object? value)
    {
        var sensitive = SensitiveFields.Contains(property) || (entry.Entity is User && SensitiveUserFields.Contains(property));
        return sensitive && value is not null ? Masked : value;
    }

    private void Flush()
    {
        if (_pending.Count == 0)
        {
            return;
        }

        using (logger.BeginScope(LogCategories.Scope(LogCategories.Audit)))
        {
            foreach (var audit in _pending)
            {
                var key = string.Join(",", audit.Entry.Properties.Where(p => p.Metadata.IsPrimaryKey()).Select(p => p.CurrentValue));
                logger.LogInformation(
                    "Auditoría {Operation} {Entity} {EntityId} por usuario {UserId}: {@Changes}",
                    audit.Operation,
                    audit.Entry.Metadata.ClrType.Name,
                    key,
                    audit.UserId,
                    audit.Changes);
            }
        }

        _pending = [];
    }

    private sealed record PendingAudit(EntityEntry Entry, string Operation, List<FieldChange> Changes, int? UserId);

    private sealed record FieldChange(string Field, object? Old, object? New);
}
