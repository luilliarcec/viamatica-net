using Viamatica.Api.Configuration;
using Viamatica.Api.Http;
using Viamatica.Application.Common;
using Viamatica.Application.Contracts;
using Viamatica.Application.Reporting;

namespace Viamatica.Api.Endpoints;

internal static class ContractEndpoints
{
    public static RouteGroupBuilder MapServiceCatalogEndpoints(this RouteGroupBuilder api)
    {
        var services = api.MapGroup("/services").WithTags("Servicios");
        services.MapGet("/", async (ServiceCatalogService s, CancellationToken ct) => TypedResults.Ok(await s.GetServicesAsync(ct)))
            .WithName("GetServices").Produces<IReadOnlyList<ServiceDto>>();
        services.MapGet("/{id:int}", async (int id, ServiceCatalogService s, CancellationToken ct) => (await s.GetServiceAsync(id, ct)).ToOk())
            .WithName("GetService").Produces<ServiceDto>();

        var serviceAdmin = services.MapGroup("/").RequireAuthorization(Policies.Admin);
        serviceAdmin.MapPost("/", async (ServiceRequest request, ServiceCatalogService s, CancellationToken ct) =>
                (await s.CreateServiceAsync(request, ct)).ToCreated(x => $"/api/services/{x.Id}"))
            .WithName("CreateService").Produces<ServiceDto>(StatusCodes.Status201Created).ProducesValidationProblem();
        serviceAdmin.MapPut("/{id:int}", async (int id, ServiceRequest request, ServiceCatalogService s, CancellationToken ct) =>
                (await s.UpdateServiceAsync(id, request, ct)).ToOk())
            .WithName("UpdateService").Produces<ServiceDto>();
        serviceAdmin.MapDelete("/{id:int}", async (int id, ServiceCatalogService s, CancellationToken ct) => (await s.DeleteServiceAsync(id, ct)).ToNoContent())
            .WithName("DeleteService");

        var methods = api.MapGroup("/payment-methods").WithTags("Formas de pago");
        methods.MapGet("/", async (ServiceCatalogService s, CancellationToken ct) => TypedResults.Ok(await s.GetPaymentMethodsAsync(ct)))
            .WithName("GetPaymentMethods").Produces<IReadOnlyList<PaymentMethodDto>>();

        var methodAdmin = methods.MapGroup("/").RequireAuthorization(Policies.Admin);
        methodAdmin.MapPost("/", async (PaymentMethodRequest request, ServiceCatalogService s, CancellationToken ct) =>
                (await s.CreatePaymentMethodAsync(request, ct)).ToCreated(x => $"/api/payment-methods/{x.Id}"))
            .WithName("CreatePaymentMethod").Produces<PaymentMethodDto>(StatusCodes.Status201Created);
        methodAdmin.MapPut("/{id:int}", async (int id, PaymentMethodRequest request, ServiceCatalogService s, CancellationToken ct) =>
                (await s.UpdatePaymentMethodAsync(id, request, ct)).ToOk())
            .WithName("UpdatePaymentMethod").Produces<PaymentMethodDto>();
        methodAdmin.MapDelete("/{id:int}", async (int id, ServiceCatalogService s, CancellationToken ct) => (await s.DeletePaymentMethodAsync(id, ct)).ToNoContent())
            .WithName("DeletePaymentMethod");

        return api;
    }

    public static RouteGroupBuilder MapContractEndpoints(this RouteGroupBuilder api)
    {
        var contracts = api.MapGroup("/contracts").WithTags("Contratos").RequireAuthorization(Policies.CajeroOrAdmin);

        contracts.MapGet("/", async ([AsParameters] ContractFilter filter, ContractService s, CancellationToken ct) => TypedResults.Ok(await s.GetPagedAsync(filter, ct)))
            .WithName("GetContracts").Produces<PagedResult<ContractDto>>();
        contracts.MapGet("/{id:int}", async (int id, ContractService s, CancellationToken ct) => (await s.GetByIdAsync(id, ct)).ToOk())
            .WithName("GetContract").Produces<ContractDto>();

        var cashier = contracts.MapGroup("/").RequireAuthorization(Policies.Cajero);
        cashier.MapPost("/", async (CreateContractRequest request, ContractService s, CancellationToken ct) =>
                (await s.CreateAsync(request, ct)).ToCreated(c => $"/api/contracts/{c.Id}"))
            .WithName("CreateContract")
            .WithSummary("Contrata un servicio (estado VIG, vigente 12 meses)")
            .Produces<ContractDto>(StatusCodes.Status201Created);
        cashier.MapPost("/{id:int}/change-service", async (int id, ChangeServiceRequest request, ContractService s, CancellationToken ct) =>
                (await s.ChangeServiceAsync(id, request, ct)).ToCreated(c => $"/api/contracts/{c.Id}"))
            .WithName("ChangeContractService")
            .WithSummary("Cambio de servicio: el contrato actual queda SUS y se crea uno REN con la misma fecha fin")
            .Produces<ContractDto>(StatusCodes.Status201Created);
        cashier.MapPost("/{id:int}/change-payment-method", async (int id, ChangePaymentMethodRequest request, ContractService s, CancellationToken ct) =>
                (await s.ChangePaymentMethodAsync(id, request, ct)).ToOk())
            .WithName("ChangeContractPaymentMethod").Produces<ContractDto>();
        cashier.MapPost("/{id:int}/cancel", async (int id, ContractService s, CancellationToken ct) => (await s.CancelAsync(id, ct)).ToOk())
            .WithName("CancelContract")
            .WithSummary("Cancela el contrato: estado CAN y fecha fin = fecha de cancelación")
            .Produces<ContractDto>();

        contracts.MapDelete("/{id:int}", async (int id, ContractService s, CancellationToken ct) => (await s.DeleteAsync(id, ct)).ToNoContent())
            .RequireAuthorization(Policies.Admin)
            .WithName("DeleteContract");

        return api;
    }

    public static RouteGroupBuilder MapPaymentEndpoints(this RouteGroupBuilder api)
    {
        var payments = api.MapGroup("/payments").WithTags("Pagos").RequireAuthorization(Policies.CajeroOrAdmin);

        payments.MapGet("/", async ([AsParameters] PaymentFilter filter, PaymentService s, CancellationToken ct) => TypedResults.Ok(await s.GetPagedAsync(filter, ct)))
            .WithName("GetPayments").Produces<PagedResult<PaymentDto>>();
        payments.MapGet("/{id:int}", async (int id, PaymentService s, CancellationToken ct) => (await s.GetByIdAsync(id, ct)).ToOk())
            .WithName("GetPayment").Produces<PaymentDto>();
        payments.MapPost("/", async (RegisterPaymentRequest request, PaymentService s, CancellationToken ct) =>
                (await s.RegisterAsync(request, ct)).ToCreated(p => $"/api/payments/{p.Id}"))
            .RequireAuthorization(Policies.Cajero)
            .WithName("RegisterPayment").Produces<PaymentDto>(StatusCodes.Status201Created);
        payments.MapDelete("/{id:int}", async (int id, PaymentService s, CancellationToken ct) => (await s.DeleteAsync(id, ct)).ToNoContent())
            .RequireAuthorization(Policies.Admin)
            .WithName("DeletePayment");

        return api;
    }

    public static RouteGroupBuilder MapReportEndpoints(this RouteGroupBuilder api)
    {
        var reports = api.MapGroup("/reports").WithTags("Reportes");

        reports.MapGet("/welcome", async (ReportService s, CancellationToken ct) => (await s.GetWelcomeAsync(ct)).ToOk())
            .WithName("GetWelcome")
            .WithSummary("Datos del usuario y turnos atendidos hoy según su rol (stored procedure usp_welcome_attended_turns)")
            .Produces<WelcomeDto>();

        reports.MapGet("/dashboard", async ([AsParameters] DashboardRequest request, ReportService s, CancellationToken ct) => (await s.GetDashboardAsync(request, ct)).ToOk())
            .RequireAuthorization(Policies.Admin)
            .WithName("GetDashboard")
            .WithSummary("Indicadores de usuarios, cajas, cajeros y gestores (stored procedure usp_dashboard_indicators)")
            .Produces<DashboardDto>()
            .ProducesValidationProblem();

        return api;
    }
}
