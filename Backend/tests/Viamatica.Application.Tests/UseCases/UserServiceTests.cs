using NSubstitute;
using Viamatica.Application.Abstractions;
using Viamatica.Application.Common;
using Viamatica.Application.Identity;
using Viamatica.Application.Tests.Fakes;
using Viamatica.Domain.CashManagement;
using Viamatica.Domain.Common;
using Viamatica.Domain.Identity;

namespace Viamatica.Application.Tests.UseCases;

public sealed class UserServiceTests
{
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly IRoleRepository _roles = Substitute.For<IRoleRepository>();
    private readonly IUserQueries _queries = Substitute.For<IUserQueries>();

    public UserServiceTests()
    {
        _roles.GetByIdAsync(3, Arg.Any<CancellationToken>()).Returns(Builders.Cajero);
        _roles.GetByCodeAsync(RoleCodes.Cajero, Arg.Any<CancellationToken>()).Returns(Builders.Cajero);
    }

    private UserService Service(FakeCurrentUser actor) => new(
        _users,
        _roles,
        Substitute.For<IUserSessionRepository>(),
        Substitute.For<ICashRepository>(),
        _queries,
        Substitute.For<IUnitOfWork>(),
        Substitute.For<IPasswordHasher>(),
        Substitute.For<ISpreadsheetReader>(),
        actor,
        new FakeClock(),
        Validators.For<CreateUserRequest>(),
        Validators.For<UpdateUserRequest>(),
        Validators.For<ChangeUserStatusRequest>());

    private static CreateUserRequest ValidRequest(string username = "cajero09") =>
        new(username, "Cajero123", $"{username}@viamatica.test", "0911111111", "Pedro", "López", 3);

    [Fact]
    public async Task Gestor_crea_usuario_pendiente_de_aprobacion()
    {
        User? created = null;
        _users.When(u => u.Add(Arg.Any<User>())).Do(call => created = call.Arg<User>());

        await Service(new FakeCurrentUser(2, RoleCodes.Gestor)).CreateAsync(ValidRequest());

        Assert.NotNull(created);
        Assert.Equal(UserStatus.PendingApproval, created.StatusId);
        Assert.Equal(2, created.CreatedBy);
    }

    [Fact]
    public async Task Nombre_de_usuario_duplicado_es_conflicto()
    {
        _users.UsernameExistsAsync("cajero09", Arg.Any<CancellationToken>()).Returns(true);

        var result = await Service(new FakeCurrentUser(1, RoleCodes.Admin)).CreateAsync(ValidRequest());

        Assert.Equal(ErrorType.Conflict, result.Error!.Type);
        _users.DidNotReceive().Add(Arg.Any<User>());
    }

    [Fact]
    public async Task Correo_duplicado_es_conflicto()
    {
        _users.EmailExistsAsync("cajero09@viamatica.test", null, Arg.Any<CancellationToken>()).Returns(true);

        var result = await Service(new FakeCurrentUser(1, RoleCodes.Admin)).CreateAsync(ValidRequest());

        Assert.Equal("user.email.duplicated", result.Error!.Code);
    }

    [Fact]
    public async Task Datos_invalidos_devuelven_errores_por_campo()
    {
        var result = await Service(new FakeCurrentUser(1, RoleCodes.Admin))
            .CreateAsync(new CreateUserRequest("caje_01", "clave", "correo", "12A", "", "", 0));

        Assert.Equal(ErrorType.Validation, result.Error!.Type);
        Assert.Contains("username", result.Error.Details!.Keys);
        Assert.Contains("password", result.Error.Details.Keys);
        Assert.Contains("identification", result.Error.Details.Keys);
    }

    [Fact]
    public async Task Gestor_no_ve_usuarios_creados_por_otros()
    {
        var other = new UserDto(9, "cajero09", "Pedro", "López", "Pedro López", "x@y.com", "0911111111",
            new RoleDto(3, RoleCodes.Cajero, "Cajero"), new StatusDto("ACT", "Activo"), DateTimeOffset.Now,
            new UserSummaryDto(1, "admin001", "Admin"), null, null, null);
        _queries.GetByIdAsync(9, Arg.Any<CancellationToken>()).Returns(other);

        var asGestor = await Service(new FakeCurrentUser(2, RoleCodes.Gestor)).GetByIdAsync(9);
        var asAdmin = await Service(new FakeCurrentUser(1, RoleCodes.Admin)).GetByIdAsync(9);

        Assert.Equal(ErrorType.NotFound, asGestor.Error!.Type);
        Assert.True(asAdmin.IsSuccess);
    }

    [Fact]
    public async Task Gestor_lista_solo_sus_usuarios()
    {
        await Service(new FakeCurrentUser(2, RoleCodes.Gestor)).GetPagedAsync(new UserFilter());
        await _queries.Received(1).GetPagedAsync(Arg.Any<UserFilter>(), 2, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Gestor_no_puede_rechazar_usuarios()
    {
        var result = await Service(new FakeCurrentUser(2, RoleCodes.Gestor)).RejectAsync(5);
        Assert.Equal(ErrorType.Forbidden, result.Error!.Type);
    }

    [Fact]
    public async Task Carga_masiva_reporta_filas_invalidas_sin_detener_la_carga()
    {
        var reader = Substitute.For<ISpreadsheetReader>();
        reader.Read(Arg.Any<UploadedFile>()).Returns(
        [
            Row(("username", "cajero10"), ("password", "Cajero123"), ("email", "c10@v.test"), ("identification", "0911111110"), ("firstname", "Ana"), ("lastname", "Ríos"), ("role", "CAJERO")),
            Row(("usuario", "cajero11"), ("contrasena", "Cajero123"), ("correo", "c11@v.test"), ("identificacion", "0911111111"), ("nombres", "Luis"), ("apellidos", "Mora"), ("rol", "cajero")),
            Row(("usuario", "cajero12"), ("contrasena", "sinmayuscula1"), ("correo", "c12@v.test"), ("identificacion", "0911111112"), ("nombres", "Eva"), ("apellidos", "Paz"), ("rol", "CAJERO")),
            Row(("usuario", "cajero13"), ("contrasena", "Cajero123"), ("correo", "c13@v.test"), ("identificacion", "0911111113"), ("nombres", "Iván"), ("apellidos", "Gil"), ("rol", "ADMIN")),
        ]);
        var service = new UserService(
            _users, _roles, Substitute.For<IUserSessionRepository>(), Substitute.For<ICashRepository>(), _queries,
            Substitute.For<IUnitOfWork>(), Substitute.For<IPasswordHasher>(), reader, new FakeCurrentUser(1, RoleCodes.Admin), new FakeClock(),
            Validators.For<CreateUserRequest>(), Validators.For<UpdateUserRequest>(), Validators.For<ChangeUserStatusRequest>());

        var result = await service.BulkCreateAsync(new UploadedFile("usuarios.csv", 100, Stream.Null));

        Assert.Equal(4, result.Value.TotalRows);
        Assert.Equal(2, result.Value.Created);
        Assert.Equal([4, 5], result.Value.Errors.Select(e => e.Row));
    }

    [Fact]
    public async Task Carga_masiva_rechaza_extensiones_no_soportadas()
    {
        var result = await Service(new FakeCurrentUser(1, RoleCodes.Admin)).BulkCreateAsync(new UploadedFile("usuarios.pdf", 100, Stream.Null));
        Assert.Equal("bulk.extension", result.Error!.Code);
    }

    private static Dictionary<string, string?> Row(params (string Key, string Value)[] cells) =>
        cells.ToDictionary(c => c.Key, c => (string?)c.Value, StringComparer.OrdinalIgnoreCase);
}
