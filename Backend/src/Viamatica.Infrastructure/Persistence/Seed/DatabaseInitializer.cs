using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Viamatica.Infrastructure.Persistence.Seed;

/// <summary>Aplica las migraciones (incluidos los stored procedures) y el seed al arrancar, esperando a que SQL Server esté listo.</summary>
public static class DatabaseInitializer
{
    private const int MaxAttempts = 30;
    private static readonly TimeSpan Delay = TimeSpan.FromSeconds(5);

    public static async Task InitializeDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(DatabaseInitializer));

        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await db.Database.MigrateAsync(cancellationToken);
                break;
            }
            catch (SqlException ex) when (attempt < MaxAttempts)
            {
                logger.LogWarning("SQL Server aún no está disponible (intento {Attempt}/{MaxAttempts}): {Message}", attempt, MaxAttempts, ex.Message);
                await Task.Delay(Delay, cancellationToken);
            }
        }

        logger.LogInformation("Migraciones aplicadas");
        await scope.ServiceProvider.GetRequiredService<DatabaseSeeder>().SeedAsync(cancellationToken);
    }
}
