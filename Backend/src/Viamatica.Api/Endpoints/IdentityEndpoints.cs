using Viamatica.Api.Configuration;
using Viamatica.Api.Http;
using Viamatica.Application.Common;
using Viamatica.Application.Identity;

namespace Viamatica.Api.Endpoints;

internal static class IdentityEndpoints
{
    public const string LoginRateLimit = "login";

    public static RouteGroupBuilder MapAuthEndpoints(this RouteGroupBuilder api)
    {
        var auth = api.MapGroup("/auth").WithTags("Autenticación");

        auth.MapPost("/login", async (LoginRequest request, AuthService service, CancellationToken ct) =>
                (await service.LoginAsync(request, ct)).ToOk())
            .AllowAnonymous()
            .RequireRateLimiting(LoginRateLimit)
            .WithName("Login")
            .WithSummary("Inicia sesión")
            .WithDescription("Valida usuario y contraseña, abre una sesión y devuelve un JWT firmado y cifrado (JWE). Tres intentos fallidos bloquean la cuenta.")
            .Produces<LoginResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        auth.MapPost("/logout", async (AuthService service, CancellationToken ct) => (await service.LogoutAsync(ct)).ToNoContent())
            .WithName("Logout")
            .WithSummary("Cierra la sesión actual y libera la caja abierta")
            .Produces(StatusCodes.Status204NoContent);

        auth.MapGet("/me", async (AuthService service, CancellationToken ct) => (await service.GetProfileAsync(ct)).ToOk())
            .WithName("GetProfile")
            .WithSummary("Datos del usuario autenticado")
            .Produces<ProfileDto>();

        auth.MapPost("/forgot-password", async (ForgotPasswordRequest request, AuthService service, CancellationToken ct) =>
                (await service.ForgotPasswordAsync(request, ct)).ToAccepted())
            .AllowAnonymous()
            .RequireRateLimiting(LoginRateLimit)
            .WithName("ForgotPassword")
            .WithSummary("Envía un enlace de recuperación al correo (responde igual exista o no)")
            .Produces(StatusCodes.Status202Accepted)
            .ProducesValidationProblem();

        auth.MapPost("/reset-password", async (ResetPasswordRequest request, AuthService service, CancellationToken ct) =>
                (await service.ResetPasswordAsync(request, ct)).ToNoContent())
            .AllowAnonymous()
            .WithName("ResetPassword")
            .WithSummary("Restablece la contraseña con el token recibido por correo")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem();

        return api;
    }

    public static RouteGroupBuilder MapCatalogEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/menu", async (CatalogService service, CancellationToken ct) => TypedResults.Ok(await service.GetMenuAsync(ct)))
            .WithTags("Menú y catálogos")
            .WithName("GetMenu")
            .WithSummary("Menú del usuario autenticado, desde la base de datos y según su rol");

        api.MapGet("/roles", async (CatalogService service, CancellationToken ct) => TypedResults.Ok(await service.GetRolesAsync(ct)))
            .WithTags("Menú y catálogos")
            .WithName("GetRoles");

        var catalogs = api.MapGroup("/catalogs").WithTags("Menú y catálogos");
        catalogs.MapGet("/user-statuses", async (CatalogService s, CancellationToken ct) => TypedResults.Ok(await s.GetUserStatusesAsync(ct)));
        catalogs.MapGet("/attention-types", async (CatalogService s, CancellationToken ct) => TypedResults.Ok(await s.GetAttentionTypesAsync(ct)));
        catalogs.MapGet("/attention-statuses", async (CatalogService s, CancellationToken ct) => TypedResults.Ok(await s.GetAttentionStatusesAsync(ct)));
        catalogs.MapGet("/contract-statuses", async (CatalogService s, CancellationToken ct) => TypedResults.Ok(await s.GetContractStatusesAsync(ct)));

        return api;
    }

    public static RouteGroupBuilder MapUserEndpoints(this RouteGroupBuilder api)
    {
        var users = api.MapGroup("/users").WithTags("Usuarios").RequireAuthorization(Policies.AdminOrGestor);

        users.MapGet("/", async ([AsParameters] UserFilter filter, UserService service, CancellationToken ct) =>
                TypedResults.Ok(await service.GetPagedAsync(filter, ct)))
            .WithName("GetUsers")
            .WithSummary("Lista paginada de gestores y cajeros (el gestor solo ve los que creó)")
            .Produces<PagedResult<UserDto>>();

        users.MapGet("/pending-approval", async (UserService service, CancellationToken ct) => TypedResults.Ok(await service.GetPendingApprovalAsync(ct)))
            .WithName("GetPendingApprovalUsers")
            .WithSummary("Usuarios pendientes de aprobación");

        users.MapGet("/cashiers", async (UserService service, CancellationToken ct) => TypedResults.Ok(await service.GetActiveCashiersAsync(ct)))
            .WithName("GetActiveCashiers")
            .WithSummary("Cajeros activos (para asignarlos a cajas)");

        users.MapGet("/{id:int}", async (int id, UserService service, CancellationToken ct) => (await service.GetByIdAsync(id, ct)).ToOk())
            .WithName("GetUser")
            .Produces<UserDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        users.MapPost("/", async (CreateUserRequest request, UserService service, CancellationToken ct) =>
                (await service.CreateAsync(request, ct)).ToCreated(u => $"/api/users/{u.Id}"))
            .WithName("CreateUser")
            .WithSummary("Crea un gestor o cajero (activo si lo crea un administrador; pendiente de aprobación si lo crea un gestor)")
            .Produces<UserDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        users.MapPut("/{id:int}", async (int id, UpdateUserRequest request, UserService service, CancellationToken ct) =>
                (await service.UpdateAsync(id, request, ct)).ToOk())
            .RequireAuthorization(Policies.Admin)
            .WithName("UpdateUser")
            .Produces<UserDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        users.MapPatch("/{id:int}/status", async (int id, ChangeUserStatusRequest request, UserService service, CancellationToken ct) =>
                (await service.ChangeStatusAsync(id, request, ct)).ToNoContent())
            .RequireAuthorization(Policies.Admin)
            .WithName("ChangeUserStatus")
            .WithSummary("Cambia el estado (ACT, INA, BLO); al inactivar o bloquear se cierran sus sesiones");

        users.MapPost("/{id:int}/approve", async (int id, UserService service, CancellationToken ct) => (await service.ApproveAsync(id, ct)).ToNoContent())
            .RequireAuthorization(Policies.Admin)
            .WithName("ApproveUser");

        users.MapPost("/{id:int}/reject", async (int id, UserService service, CancellationToken ct) => (await service.RejectAsync(id, ct)).ToNoContent())
            .RequireAuthorization(Policies.Admin)
            .WithName("RejectUser")
            .WithSummary("Rechaza un usuario pendiente (eliminación lógica)");

        users.MapDelete("/{id:int}", async (int id, UserService service, CancellationToken ct) => (await service.DeleteAsync(id, ct)).ToNoContent())
            .RequireAuthorization(Policies.Admin)
            .WithName("DeleteUser")
            .WithSummary("Eliminación lógica del usuario");

        users.MapPost("/bulk", async (IFormFile file, UserService service, CancellationToken ct) =>
                (await service.BulkCreateAsync(file.ToUploadedFile(), ct)).ToOk())
            .RequireAuthorization(Policies.Admin)
            .DisableAntiforgery()
            .WithName("BulkCreateUsers")
            .WithSummary("Carga masiva de gestores y cajeros desde .xlsx o .csv")
            .Produces<BulkUploadResult>()
            .ProducesValidationProblem();

        return api;
    }

    public static UploadedFile ToUploadedFile(this IFormFile file) => new(file.FileName, file.Length, file.OpenReadStream());
}
