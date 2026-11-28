using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Viamatica.Application.CashManagement;
using Viamatica.Application.Contracts;
using Viamatica.Application.Customers;
using Viamatica.Application.Identity;
using Viamatica.Application.Reporting;

namespace Viamatica.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly, ServiceLifetime.Singleton);

        services.AddScoped<AuthService>();
        services.AddScoped<UserService>();
        services.AddScoped<CatalogService>();
        services.AddScoped<ClientService>();
        services.AddScoped<CashService>();
        services.AddScoped<TurnService>();
        services.AddScoped<AttentionService>();
        services.AddScoped<ServiceCatalogService>();
        services.AddScoped<ContractService>();
        services.AddScoped<PaymentService>();
        services.AddScoped<ReportService>();

        return services;
    }
}
