using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using Viamatica.Application.Abstractions;
using Viamatica.Application.Common;
using Viamatica.Application.Identity;
using Viamatica.Application.Tests.Fakes;
using Viamatica.Domain.CashManagement;
using Viamatica.Domain.Common;
using Viamatica.Domain.Identity;

namespace Viamatica.Application.Tests.UseCases;

public sealed class AuthServiceTests
{
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly IUserSessionRepository _sessions = Substitute.For<IUserSessionRepository>();
    private readonly IPasswordHasher _hasher = Substitute.For<IPasswordHasher>();
    private readonly ITokenService _tokens = Substitute.For<ITokenService>();
    private readonly ISecurityEventLog _securityLog = Substitute.For<ISecurityEventLog>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly AuthService _service;

    public AuthServiceTests()
    {
        _tokens.Lifetime.Returns(TimeSpan.FromHours(8));
        _tokens.Create(Arg.Any<User>(), Arg.Any<UserSession>()).Returns(new AccessToken("jwe-token", DateTimeOffset.MaxValue));
        _sessions.GetActiveByUserAsync(Arg.Any<int>(), Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>()).Returns([]);

        _service = new AuthService(
            _users,
            _sessions,
            Substitute.For<IPasswordResetTokenRepository>(),
            Substitute.For<ICashRepository>(),
            Substitute.For<IUserQueries>(),
            _unitOfWork,
            _hasher,
            _tokens,
            Substitute.For<IEmailSender>(),
            new FakeCurrentUser(0, string.Empty),
            new FakeClock(),
            _securityLog,
            Options.Create(new PortalOptions()),
            Validators.For<LoginRequest>(),
            Validators.For<ForgotPasswordRequest>(),
            Validators.For<ResetPasswordRequest>(),
            NullLogger<AuthService>.Instance);
    }

    [Fact]
    public async Task Login_valido_abre_sesion_y_devuelve_token()
    {
        var user = Builders.User(3, Builders.Cajero, "cajero01");
        _users.GetByUsernameAsync("cajero01", Arg.Any<CancellationToken>()).Returns(user);
        _hasher.Verify("hash", "Cajero123").Returns(true);

        var result = await _service.LoginAsync(new LoginRequest("cajero01", "Cajero123"));

        Assert.True(result.IsSuccess);
        Assert.Equal("jwe-token", result.Value.AccessToken);
        Assert.Equal(RoleCodes.Cajero, result.Value.User.Role.Code);
        _sessions.Received(1).Add(Arg.Is<UserSession>(s => s.UserId == 3));
        _securityLog.Received(1).LoginSucceeded(user, Arg.Any<Guid>(), Arg.Any<string?>());
    }

    [Fact]
    public async Task Login_con_campos_vacios_no_consulta_la_base()
    {
        var result = await _service.LoginAsync(new LoginRequest("", ""));

        Assert.Equal(ErrorType.Validation, result.Error!.Type);
        await _users.DidNotReceiveWithAnyArgs().GetByUsernameAsync(default!);
    }

    [Fact]
    public async Task Tercer_intento_fallido_bloquea_y_responde_403()
    {
        var user = Builders.User(3, Builders.Cajero, "cajero01");
        _users.GetByUsernameAsync("cajero01", Arg.Any<CancellationToken>()).Returns(user);
        _hasher.Verify(Arg.Any<string>(), Arg.Any<string>()).Returns(false);

        var first = await _service.LoginAsync(new LoginRequest("cajero01", "Mala1234"));
        var second = await _service.LoginAsync(new LoginRequest("cajero01", "Mala1234"));
        var third = await _service.LoginAsync(new LoginRequest("cajero01", "Mala1234"));

        Assert.Equal(ErrorType.Unauthorized, first.Error!.Type);
        Assert.Equal(ErrorType.Unauthorized, second.Error!.Type);
        Assert.Equal(ErrorType.Forbidden, third.Error!.Type);
        Assert.Equal(UserStatus.Blocked, user.StatusId);
        _securityLog.Received(1).UserLocked(user, Arg.Any<string?>());
    }

    [Fact]
    public async Task Cuenta_bloqueada_responde_403_aun_con_la_contrasena_correcta()
    {
        var user = Builders.User(3, Builders.Cajero, "cajero01");
        for (var i = 0; i < User.MaxFailedLoginAttempts; i++)
        {
            user.RegisterFailedLogin();
        }

        _users.GetByUsernameAsync("cajero01", Arg.Any<CancellationToken>()).Returns(user);
        _hasher.Verify(Arg.Any<string>(), Arg.Any<string>()).Returns(true);

        var result = await _service.LoginAsync(new LoginRequest("cajero01", "Cajero123"));

        Assert.Equal(ErrorType.Forbidden, result.Error!.Type);
        Assert.Equal("auth.blocked", result.Error.Code);
    }

    [Fact]
    public async Task Usuario_pendiente_de_aprobacion_responde_403()
    {
        var user = Builders.User(5, Builders.Cajero, "cajero05", creatorId: 2, creatorRole: RoleCodes.Gestor);
        _users.GetByUsernameAsync("cajero05", Arg.Any<CancellationToken>()).Returns(user);
        _hasher.Verify(Arg.Any<string>(), Arg.Any<string>()).Returns(true);

        var result = await _service.LoginAsync(new LoginRequest("cajero05", "Cajero123"));

        Assert.Equal("auth.pending_approval", result.Error!.Code);
    }

    [Fact]
    public async Task Usuario_inexistente_responde_401_generico()
    {
        var result = await _service.LoginAsync(new LoginRequest("noexiste1", "Clave1234"));

        Assert.Equal(ErrorType.Unauthorized, result.Error!.Type);
        Assert.Equal("Usuario o contraseña incorrectos.", result.Error.Message);
    }
}
