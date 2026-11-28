using Serilog;
using Serilog.Events;
using Viamatica.Infrastructure.Logging;

namespace Viamatica.Api.Configuration;

internal static class SerilogConfiguration
{
    private const string Template =
        "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {SourceContext} {Message:lj} {Properties:j}{NewLine}{Exception}";

    /// <summary>
    /// Destinos: consola y tres archivos diarios en <c>Logging:Directory</c> (por defecto <c>logs/</c>):
    /// <c>app-*.log</c> (todo), <c>audit-*.log</c> (altas, cambios y bajas) y <c>security-*.log</c> (inicios de sesión y alertas de acceso).
    /// </summary>
    public static void Configure(HostBuilderContext context, IServiceProvider services, LoggerConfiguration logger)
    {
        var directory = context.Configuration["Logging:Directory"] ?? "logs";
        var audit = $"{LogCategories.PropertyName} = '{LogCategories.Audit}'";
        var security = $"{LogCategories.PropertyName} = '{LogCategories.Security}' or SourceContext = 'Viamatica.Api.Security'";

        logger
            .ReadFrom.Configuration(context.Configuration)
            .ReadFrom.Services(services)
            .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
            .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
            .MinimumLevel.Override("Microsoft.AspNetCore.DataProtection", LogEventLevel.Error) // la API no usa cookies ni antiforgery
            .Enrich.FromLogContext()
            .Enrich.WithMachineName()
            .Enrich.WithProperty("Application", "Viamatica.Api")
            .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}")
            .WriteTo.File(Path.Combine(directory, "app-.log"), rollingInterval: RollingInterval.Day, outputTemplate: Template, retainedFileCountLimit: 31)
            .WriteTo.Logger(sub => sub
                .Filter.ByIncludingOnly(audit)
                .WriteTo.File(Path.Combine(directory, "audit-.log"), rollingInterval: RollingInterval.Day, outputTemplate: Template, retainedFileCountLimit: 90))
            .WriteTo.Logger(sub => sub
                .Filter.ByIncludingOnly(security)
                .WriteTo.File(Path.Combine(directory, "security-.log"), rollingInterval: RollingInterval.Day, outputTemplate: Template, retainedFileCountLimit: 90));
    }
}
