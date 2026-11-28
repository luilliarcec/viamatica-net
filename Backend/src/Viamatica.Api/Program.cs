using System.Threading.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;
using Serilog;
using Serilog.Context;
using Viamatica.Api.Configuration;
using Viamatica.Api.Endpoints;
using Viamatica.Api.Http;
using Viamatica.Application;
using Viamatica.Application.Abstractions;
using Viamatica.Infrastructure;
using Viamatica.Infrastructure.Persistence.Seed;
using Viamatica.Infrastructure.Security;

Log.Logger = new LoggerConfiguration().WriteTo.Console().CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);
    builder.Host.UseSerilog(SerilogConfiguration.Configure);

    builder.Services.AddHttpContextAccessor();
    builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();
    builder.Services.AddApplication();
    builder.Services.AddInfrastructure(builder.Configuration);
    builder.Services.AddJweAuthentication();

    builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
        context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier);
    builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
    builder.Services.AddOpenApi(options => options.AddDocumentTransformer<BearerSecuritySchemeTransformer>());
    builder.Services.AddHealthChecks();

    builder.Services.AddRateLimiter(options =>
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.AddPolicy(IdentityEndpoints.LoginRateLimit, context => RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = 20, Window = TimeSpan.FromMinutes(1) }));
    });

    var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
    builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
        .WithOrigins(allowedOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod()));

    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        // La API corre detrás de nginx (frontend) en Docker.
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
    });

    var app = builder.Build();

    if (app.Configuration.GetValue("Database:InitializeOnStartup", defaultValue: true))
    {
        await app.Services.InitializeDatabaseAsync();
    }

    app.UseForwardedHeaders();

    // Antes del manejador de excepciones para registrar el código HTTP final (400/403/409), no la excepción.
    app.UseSerilogRequestLogging(options => options.EnrichDiagnosticContext = (diagnostics, http) =>
        diagnostics.Set("UserId", http.User.FindFirst(TokenClaims.Subject)?.Value));
    app.UseExceptionHandler();
    app.UseStatusCodePages();
    app.UseCors();
    app.UseAuthentication();
    app.Use(async (context, next) =>
    {
        using (LogContext.PushProperty("UserId", context.User.FindFirst(TokenClaims.Subject)?.Value))
        using (LogContext.PushProperty("RequestId", context.Request.Headers["X-Request-Id"].FirstOrDefault() ?? context.TraceIdentifier))
        {
            await next(context);
        }
    });
    app.UseAuthorization();
    app.UseRateLimiter();

    if (app.Configuration.GetValue("Swagger:Enabled", defaultValue: true))
    {
        app.MapOpenApi().AllowAnonymous();
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/openapi/v1.json", "Viamatica API v1");
            options.RoutePrefix = "swagger";
            options.DocumentTitle = "Viamatica - API de gestión de caja";
        });
    }

    app.MapHealthChecks("/health").AllowAnonymous();

    var api = app.MapGroup("/api")
        .RequireAuthorization()
        .AddEndpointFilter<ProblemLoggingFilter>();

    api.MapAuthEndpoints()
        .MapCatalogEndpoints()
        .MapUserEndpoints()
        .MapClientEndpoints()
        .MapCashEndpoints()
        .MapTurnEndpoints()
        .MapAttentionEndpoints()
        .MapServiceCatalogEndpoints()
        .MapContractEndpoints()
        .MapPaymentEndpoints()
        .MapReportEndpoints();

    await app.RunAsync();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "La API terminó por un error al iniciar");
    throw;
}
finally
{
    await Log.CloseAndFlushAsync();
}

/// <summary>Punto de entrada (público para pruebas de integración).</summary>
public partial class Program;
