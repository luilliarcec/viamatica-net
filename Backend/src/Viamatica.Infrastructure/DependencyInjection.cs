using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Viamatica.Application.Abstractions;
using Viamatica.Application.CashManagement;
using Viamatica.Application.Contracts;
using Viamatica.Application.Customers;
using Viamatica.Application.Identity;
using Viamatica.Application.Reporting;
using Viamatica.Domain.CashManagement;
using Viamatica.Domain.Common;
using Viamatica.Domain.Contracts;
using Viamatica.Domain.Customers;
using Viamatica.Domain.Identity;
using Viamatica.Infrastructure.Email;
using Viamatica.Infrastructure.Files;
using Viamatica.Infrastructure.Logging;
using Viamatica.Infrastructure.Persistence;
using Viamatica.Infrastructure.Persistence.Interceptors;
using Viamatica.Infrastructure.Persistence.Queries;
using Viamatica.Infrastructure.Persistence.Repositories;
using Viamatica.Infrastructure.Persistence.Seed;
using Viamatica.Infrastructure.Persistence.StoredProcedures;
using Viamatica.Infrastructure.Security;
using Viamatica.Infrastructure.Time;

namespace Viamatica.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<EncryptionOptions>().Bind(configuration.GetSection(EncryptionOptions.SectionName))
            .Validate(o => !string.IsNullOrWhiteSpace(o.DataKey) && !string.IsNullOrWhiteSpace(o.BlindIndexKey), "Faltan las llaves Encryption:DataKey y Encryption:BlindIndexKey.")
            .ValidateOnStart();
        services.AddOptions<JwtOptions>().Bind(configuration.GetSection(JwtOptions.SectionName))
            .Validate(o => !string.IsNullOrWhiteSpace(o.SigningKey) && !string.IsNullOrWhiteSpace(o.EncryptionKey), "Faltan las llaves Jwt:SigningKey y Jwt:EncryptionKey.")
            .ValidateOnStart();
        services.AddOptions<SmtpOptions>().Bind(configuration.GetSection(SmtpOptions.SectionName));
        services.AddOptions<ClockOptions>().Bind(configuration.GetSection(ClockOptions.SectionName));
        services.AddOptions<PortalOptions>().Bind(configuration.GetSection(PortalOptions.SectionName));

        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IClock, BusinessClock>();
        services.AddSingleton<IFieldEncryptor, AesGcmFieldEncryptor>();
        services.AddSingleton<IBlindIndexer, HmacBlindIndexer>();
        services.AddSingleton<IPasswordHasher, IdentityPasswordHasher>();
        services.AddSingleton<ITokenService, JweTokenService>();
        services.AddSingleton<ISpreadsheetReader, MiniExcelSpreadsheetReader>();
        services.AddSingleton<ISecurityEventLog, SecurityEventLog>();
        services.AddScoped<IEmailSender, SmtpEmailSender>();

        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Falta la cadena de conexión ConnectionStrings:Default.");
        services.AddScoped<AuditSaveChangesInterceptor>();
        services.AddDbContext<AppDbContext>((provider, options) => options
            .UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure(maxRetryCount: 3))
            .AddInterceptors(provider.GetRequiredService<AuditSaveChangesInterceptor>()));
        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<AppDbContext>());

        AddRepositories(services);
        AddQueries(services);

        services.AddScoped<DatabaseSeeder>();
        return services;
    }

    private static void AddRepositories(IServiceCollection services)
    {
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRoleRepository, RoleRepository>();
        services.AddScoped<IUserSessionRepository, UserSessionRepository>();
        services.AddScoped<IPasswordResetTokenRepository, PasswordResetTokenRepository>();
        services.AddScoped<IClientRepository, ClientRepository>();
        services.AddScoped<ICashRepository, CashRepository>();
        services.AddScoped<ITurnRepository, TurnRepository>();
        services.AddScoped<IAttentionRepository, AttentionRepository>();
        services.AddScoped<IAttentionTypeRepository, AttentionTypeRepository>();
        services.AddScoped<IServiceRepository, ServiceRepository>();
        services.AddScoped<IPaymentMethodRepository, PaymentMethodRepository>();
        services.AddScoped<IContractRepository, ContractRepository>();
        services.AddScoped<IPaymentRepository, PaymentRepository>();
        services.AddScoped<ITurnCodeGenerator, SqlTurnCodeGenerator>();
    }

    private static void AddQueries(IServiceCollection services)
    {
        services.AddScoped<IUserQueries, UserQueries>();
        services.AddScoped<ICatalogQueries, CatalogQueries>();
        services.AddScoped<IClientQueries, ClientQueries>();
        services.AddScoped<ICashQueries, CashQueries>();
        services.AddScoped<ITurnQueries, TurnQueries>();
        services.AddScoped<IAttentionQueries, AttentionQueries>();
        services.AddScoped<IServiceCatalogQueries, ServiceCatalogQueries>();
        services.AddScoped<IContractQueries, ContractQueries>();
        services.AddScoped<IPaymentQueries, PaymentQueries>();
        services.AddScoped<IReportQueries, ReportQueries>();
    }
}
