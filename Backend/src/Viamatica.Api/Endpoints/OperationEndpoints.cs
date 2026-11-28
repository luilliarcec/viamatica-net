using Viamatica.Api.Configuration;
using Viamatica.Api.Http;
using Viamatica.Application.CashManagement;
using Viamatica.Application.Common;
using Viamatica.Application.Customers;

namespace Viamatica.Api.Endpoints;

internal static class OperationEndpoints
{
    public static RouteGroupBuilder MapClientEndpoints(this RouteGroupBuilder api)
    {
        var clients = api.MapGroup("/clients").WithTags("Clientes").RequireAuthorization(Policies.CajeroOrAdmin);

        clients.MapGet("/", async ([AsParameters] ClientFilter filter, ClientService service, CancellationToken ct) =>
                TypedResults.Ok(await service.GetPagedAsync(filter, ct)))
            .WithName("GetClients")
            .Produces<PagedResult<ClientDto>>();

        clients.MapGet("/{id:int}", async (int id, ClientService service, CancellationToken ct) => (await service.GetByIdAsync(id, ct)).ToOk())
            .WithName("GetClient")
            .Produces<ClientDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        clients.MapGet("/by-identification/{identification}", async (string identification, ClientService service, CancellationToken ct) =>
                (await service.GetByIdentificationAsync(identification, ct)).ToOk())
            .WithName("GetClientByIdentification")
            .WithSummary("Busca un cliente por identificación (404 si no está registrado)")
            .Produces<ClientDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        var writes = clients.MapGroup("/").RequireAuthorization(Policies.Cajero);

        writes.MapPost("/", async (CreateClientRequest request, ClientService service, CancellationToken ct) =>
                (await service.CreateAsync(request, ct)).ToCreated(c => $"/api/clients/{c.Id}"))
            .WithName("CreateClient")
            .WithSummary("Registra un cliente (una sola vez por identificación)")
            .Produces<ClientDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        writes.MapPut("/{id:int}", async (int id, UpdateClientRequest request, ClientService service, CancellationToken ct) =>
                (await service.UpdateAsync(id, request, ct)).ToOk())
            .WithName("UpdateClient")
            .Produces<ClientDto>()
            .ProducesValidationProblem();

        writes.MapPatch("/{id:int}/status", async (int id, ChangeClientStatusRequest request, ClientService service, CancellationToken ct) =>
                (await service.ChangeStatusAsync(id, request, ct)).ToNoContent())
            .WithName("ChangeClientStatus");

        writes.MapDelete("/{id:int}", async (int id, ClientService service, CancellationToken ct) => (await service.DeleteAsync(id, ct)).ToNoContent())
            .WithName("DeleteClient")
            .WithSummary("Eliminación lógica (no se permite con contratos vigentes)");

        writes.MapPost("/bulk", async (IFormFile file, ClientService service, CancellationToken ct) =>
                (await service.BulkCreateAsync(file.ToUploadedFile(), ct)).ToOk())
            .DisableAntiforgery()
            .WithName("BulkCreateClients")
            .WithSummary("Carga masiva de clientes desde .xlsx o .csv")
            .Produces<BulkUploadResult>();

        return api;
    }

    public static RouteGroupBuilder MapCashEndpoints(this RouteGroupBuilder api)
    {
        var cashes = api.MapGroup("/cashes").WithTags("Cajas");

        cashes.MapGet("/", async (CashService service, CancellationToken ct) => TypedResults.Ok(await service.GetAllAsync(ct)))
            .RequireAuthorization(Policies.AdminOrGestor)
            .WithName("GetCashes")
            .Produces<IReadOnlyList<CashDto>>();

        cashes.MapGet("/mine", async (CashService service, CancellationToken ct) => TypedResults.Ok(await service.GetMineAsync(ct)))
            .RequireAuthorization(Policies.Cajero)
            .WithName("GetMyCashes")
            .WithSummary("Cajas asignadas al cajero autenticado");

        cashes.MapGet("/{id:int}", async (int id, CashService service, CancellationToken ct) => (await service.GetByIdAsync(id, ct)).ToOk())
            .WithName("GetCash")
            .Produces<CashDto>();

        var management = cashes.MapGroup("/").RequireAuthorization(Policies.AdminOrGestor);

        management.MapPost("/", async (CreateCashRequest request, CashService service, CancellationToken ct) =>
                (await service.CreateAsync(request, ct)).ToCreated(c => $"/api/cashes/{c.Id}"))
            .WithName("CreateCash")
            .Produces<CashDto>(StatusCodes.Status201Created);

        management.MapPut("/{id:int}", async (int id, UpdateCashRequest request, CashService service, CancellationToken ct) =>
                (await service.UpdateAsync(id, request, ct)).ToOk())
            .WithName("UpdateCash")
            .Produces<CashDto>();

        management.MapDelete("/{id:int}", async (int id, CashService service, CancellationToken ct) => (await service.DeleteAsync(id, ct)).ToNoContent())
            .WithName("DeleteCash");

        management.MapPost("/{id:int}/users", async (int id, AssignCashierRequest request, CashService service, CancellationToken ct) =>
                (await service.AssignCashierAsync(id, request, ct)).ToOk())
            .WithName("AssignCashier")
            .WithSummary("Asigna un cajero a la caja (máximo 2 por caja)")
            .Produces<CashDto>()
            .ProducesProblem(StatusCodes.Status409Conflict);

        management.MapDelete("/{id:int}/users/{userId:int}", async (int id, int userId, CashService service, CancellationToken ct) =>
                (await service.UnassignCashierAsync(id, userId, ct)).ToOk())
            .WithName("UnassignCashier")
            .Produces<CashDto>();

        var cashier = cashes.MapGroup("/").RequireAuthorization(Policies.Cajero);

        cashier.MapPost("/{id:int}/open", async (int id, CashService service, CancellationToken ct) => (await service.OpenAsync(id, ct)).ToOk())
            .WithName("OpenCash")
            .WithSummary("Abre la caja para el cajero (uso exclusivo: un cajero a la vez)")
            .Produces<CashDto>()
            .ProducesProblem(StatusCodes.Status409Conflict);

        cashier.MapPost("/{id:int}/close", async (int id, CashService service, CancellationToken ct) => (await service.CloseAsync(id, ct)).ToOk())
            .WithName("CloseCash")
            .Produces<CashDto>();

        return api;
    }

    public static RouteGroupBuilder MapTurnEndpoints(this RouteGroupBuilder api)
    {
        var turns = api.MapGroup("/turns").WithTags("Turnos");

        turns.MapGet("/", async ([AsParameters] TurnFilter filter, TurnService service, CancellationToken ct) =>
                TypedResults.Ok(await service.GetPagedAsync(filter, ct)))
            .RequireAuthorization(Policies.AdminOrGestor)
            .WithName("GetTurns")
            .Produces<PagedResult<TurnDto>>();

        turns.MapGet("/queue", async (TurnService service, CancellationToken ct) => TypedResults.Ok(await service.GetQueueAsync(ct)))
            .RequireAuthorization(Policies.Cajero)
            .WithName("GetTurnQueue")
            .WithSummary("Turnos pendientes de la caja que el cajero tiene abierta");

        turns.MapGet("/{id:int}", async (int id, TurnService service, CancellationToken ct) => (await service.GetByIdAsync(id, ct)).ToOk())
            .WithName("GetTurn")
            .Produces<TurnDto>();

        var gestor = turns.MapGroup("/").RequireAuthorization(Policies.Gestor);

        gestor.MapPost("/", async (CreateTurnRequest request, TurnService service, CancellationToken ct) =>
                (await service.CreateAsync(request, ct)).ToCreated(t => $"/api/turns/{t.Id}"))
            .WithName("CreateTurn")
            .WithSummary("Asigna un turno a una caja; el código (AC0001, PS0001…) lo genera un stored procedure")
            .Produces<TurnDto>(StatusCodes.Status201Created);

        gestor.MapPut("/{id:int}", async (int id, ReassignTurnRequest request, TurnService service, CancellationToken ct) =>
                (await service.ReassignAsync(id, request, ct)).ToOk())
            .WithName("ReassignTurn")
            .WithSummary("Reasigna un turno pendiente a otra caja")
            .Produces<TurnDto>();

        gestor.MapDelete("/{id:int}", async (int id, TurnService service, CancellationToken ct) => (await service.DeleteAsync(id, ct)).ToNoContent())
            .WithName("DeleteTurn")
            .WithSummary("Eliminación lógica de un turno pendiente");

        return api;
    }

    public static RouteGroupBuilder MapAttentionEndpoints(this RouteGroupBuilder api)
    {
        var attentions = api.MapGroup("/attentions").WithTags("Atenciones");

        attentions.MapGet("/", async ([AsParameters] AttentionFilter filter, AttentionService service, CancellationToken ct) =>
                TypedResults.Ok(await service.GetPagedAsync(filter, ct)))
            .RequireAuthorization(Policies.CajeroOrAdmin)
            .WithName("GetAttentions")
            .Produces<PagedResult<AttentionDto>>();

        attentions.MapGet("/current", async (AttentionService service, CancellationToken ct) =>
                await service.GetCurrentAsync(ct) is { } attention ? Results.Ok(attention) : Results.NoContent())
            .RequireAuthorization(Policies.Cajero)
            .WithName("GetCurrentAttention")
            .WithSummary("Atención en curso del cajero (204 si no hay)")
            .Produces<AttentionDto>()
            .Produces(StatusCodes.Status204NoContent);

        attentions.MapGet("/{id:int}", async (int id, AttentionService service, CancellationToken ct) => (await service.GetByIdAsync(id, ct)).ToOk())
            .RequireAuthorization(Policies.CajeroOrAdmin)
            .WithName("GetAttention")
            .Produces<AttentionDto>();

        attentions.MapPost("/", async (StartAttentionRequest request, AttentionService service, CancellationToken ct) =>
                (await service.StartAsync(request, ct)).ToCreated(a => $"/api/attentions/{a.Id}"))
            .RequireAuthorization(Policies.Cajero)
            .WithName("StartAttention")
            .WithSummary("Inicia la atención de un turno de la caja abierta")
            .Produces<AttentionDto>(StatusCodes.Status201Created);

        attentions.MapPost("/{id:int}/finish", async (int id, FinishAttentionRequest request, AttentionService service, CancellationToken ct) =>
                (await service.FinishAsync(id, request, ct)).ToOk())
            .RequireAuthorization(Policies.Cajero)
            .WithName("FinishAttention")
            .WithSummary("Finaliza la atención como atendida o cancelada")
            .Produces<AttentionDto>();

        return api;
    }
}
