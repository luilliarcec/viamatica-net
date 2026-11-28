using NSubstitute;
using Viamatica.Application.Abstractions;
using Viamatica.Application.CashManagement;
using Viamatica.Application.Common;
using Viamatica.Application.Contracts;
using Viamatica.Application.Customers;
using Viamatica.Application.Tests.Fakes;
using Viamatica.Domain.CashManagement;
using Viamatica.Domain.Common;
using Viamatica.Domain.Common.ValueObjects;
using Viamatica.Domain.Contracts;
using Viamatica.Domain.Customers;
using Viamatica.Domain.Identity;

namespace Viamatica.Application.Tests.UseCases;

public sealed class OperationServiceTests
{
    private static readonly FakeClock Clock = new();

    [Fact]
    public async Task Cliente_con_identificacion_existente_es_conflicto()
    {
        var clients = Substitute.For<IClientRepository>();
        clients.IdentificationExistsAsync("0912345678", Arg.Any<CancellationToken>()).Returns(true);

        var result = await ClientService(clients, Substitute.For<IContractRepository>()).CreateAsync(new CreateClientRequest(
            "Rosa", "Vera", "0912345678", "rosa@correo.com", "0991112233", "Av. Principal 123 y Secundaria", "Junto al parque central"));

        Assert.Equal("client.identification.duplicated", result.Error!.Code);
        clients.DidNotReceive().Add(Arg.Any<Client>());
    }

    [Fact]
    public async Task No_se_elimina_un_cliente_con_contrato_vigente()
    {
        var clients = Substitute.For<IClientRepository>();
        clients.GetByIdAsync(1, Arg.Any<CancellationToken>()).Returns(NewClient());
        var contracts = Substitute.For<IContractRepository>();
        contracts.HasActiveForClientAsync(1, Arg.Any<CancellationToken>()).Returns(true);

        var result = await ClientService(clients, contracts).DeleteAsync(1);

        Assert.Equal(ErrorType.Conflict, result.Error!.Type);
        clients.DidNotReceive().Remove(Arg.Any<Client>());
    }

    [Fact]
    public async Task Cajero_con_otra_caja_abierta_no_puede_abrir_una_segunda()
    {
        var cashes = Substitute.For<ICashRepository>();
        var cash2 = Cash.Create("Caja 2").WithId(2);
        cashes.GetByIdAsync(2, Arg.Any<CancellationToken>()).Returns(cash2);
        cashes.GetOpenedByUserAsync(10, Arg.Any<CancellationToken>()).Returns(Cash.Create("Caja 1").WithId(1));

        var result = await CashService(cashes, Substitute.For<IUserSessionRepository>(), 10).OpenAsync(2);

        Assert.Equal("cash.user_has_open_cash", result.Error!.Code);
    }

    [Fact]
    public async Task Caja_abierta_por_otro_cajero_con_sesion_activa_no_se_puede_abrir()
    {
        var cash = Cash.Create("Caja 1").WithId(1);
        cash.AssignUser(Builders.User(10, Builders.Cajero, "cajero10"));
        cash.AssignUser(Builders.User(11, Builders.Cajero, "cajero11"));
        cash.Open(10, false, Clock.Now);

        var cashes = Substitute.For<ICashRepository>();
        cashes.GetByIdAsync(1, Arg.Any<CancellationToken>()).Returns(cash);
        var sessions = Substitute.For<IUserSessionRepository>();
        sessions.HasActiveSessionAsync(10, Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>()).Returns(true);

        var ex = await Assert.ThrowsAsync<DomainException>(() => CashService(cashes, sessions, 11).OpenAsync(1));
        Assert.Equal("cash.in_use_by_other", ex.Code);
    }

    [Fact]
    public async Task Cambio_de_servicio_agrega_un_contrato_renovado()
    {
        var client = NewClient();
        var original = Contract.Create(client, Service(1, 100), PaymentMethod.Create("Efectivo").WithId(1), Clock.Now).WithId(50);
        var contracts = Substitute.For<IContractRepository>();
        contracts.GetByIdAsync(50, Arg.Any<CancellationToken>()).Returns(original);
        var services = Substitute.For<IServiceRepository>();
        services.GetByIdAsync(2, Arg.Any<CancellationToken>()).Returns(Service(2, 300));
        Contract? added = null;
        contracts.When(c => c.Add(Arg.Any<Contract>())).Do(call => added = call.Arg<Contract>());

        await new ContractService(contracts, Substitute.For<IClientRepository>(), services, Substitute.For<IPaymentMethodRepository>(),
                Substitute.For<IContractQueries>(), Substitute.For<IUnitOfWork>(), Clock, Validators.For<CreateContractRequest>())
            .ChangeServiceAsync(50, new ChangeServiceRequest(2));

        Assert.Equal(ContractStatus.Replaced, original.StatusId);
        Assert.NotNull(added);
        Assert.Equal(ContractStatus.Renewed, added.StatusId);
        Assert.Equal(original.EndDate, added.EndDate);
    }

    [Fact]
    public async Task Cliente_no_puede_tener_dos_contratos_vigentes_del_mismo_servicio()
    {
        var clients = Substitute.For<IClientRepository>();
        clients.GetByIdAsync(1, Arg.Any<CancellationToken>()).Returns(NewClient());
        var services = Substitute.For<IServiceRepository>();
        services.GetByIdAsync(1, Arg.Any<CancellationToken>()).Returns(Service(1, 100));
        var methods = Substitute.For<IPaymentMethodRepository>();
        methods.GetByIdAsync(1, Arg.Any<CancellationToken>()).Returns(PaymentMethod.Create("Efectivo").WithId(1));
        var contracts = Substitute.For<IContractRepository>();
        contracts.HasActiveForClientAndServiceAsync(1, 1, Arg.Any<CancellationToken>()).Returns(true);

        var result = await new ContractService(contracts, clients, services, methods, Substitute.For<IContractQueries>(),
                Substitute.For<IUnitOfWork>(), Clock, Validators.For<CreateContractRequest>())
            .CreateAsync(new CreateContractRequest(1, 1, 1));

        Assert.Equal("contract.duplicated", result.Error!.Code);
    }

    [Fact]
    public async Task Turno_usa_el_codigo_generado_para_el_tipo_de_atencion()
    {
        var cashes = Substitute.For<ICashRepository>();
        cashes.GetByIdAsync(1, Arg.Any<CancellationToken>()).Returns(Cash.Create("Caja 1").WithId(1));
        var types = Substitute.For<IAttentionTypeRepository>();
        types.GetByIdAsync("PS", Arg.Any<CancellationToken>()).Returns(new AttentionType("PS", "Pago de servicio"));
        var generator = Substitute.For<ITurnCodeGenerator>();
        generator.NextAsync("PS", Clock.Today, Arg.Any<CancellationToken>()).Returns(TurnCode.From("PS", 7));
        var turns = Substitute.For<ITurnRepository>();
        Turn? added = null;
        turns.When(t => t.Add(Arg.Any<Turn>())).Do(call => added = call.Arg<Turn>());

        await new TurnService(turns, cashes, types, generator, Substitute.For<ITurnQueries>(), Substitute.For<IUnitOfWork>(),
                new FakeCurrentUser(2, RoleCodes.Gestor), Clock, Validators.For<CreateTurnRequest>())
            .CreateAsync(new CreateTurnRequest(1, "PS"));

        Assert.Equal("PS0007", added!.Code);
        Assert.Equal(2, added.AssignedByUserId);
    }

    private static ClientService ClientService(IClientRepository clients, IContractRepository contracts) => new(
        clients, contracts, Substitute.For<IClientQueries>(), Substitute.For<IUnitOfWork>(), Substitute.For<ISpreadsheetReader>(),
        Validators.For<CreateClientRequest>(), Validators.For<UpdateClientRequest>(), Validators.For<ChangeClientStatusRequest>());

    private static CashService CashService(ICashRepository cashes, IUserSessionRepository sessions, int userId) => new(
        cashes, Substitute.For<IUserRepository>(), sessions, Substitute.For<IAttentionRepository>(), Substitute.For<ICashQueries>(),
        Substitute.For<IUnitOfWork>(), new FakeCurrentUser(userId, RoleCodes.Cajero), Clock,
        Validators.For<CreateCashRequest>(), Validators.For<UpdateCashRequest>());

    private static Service Service(int id, int speed) =>
        Domain.Contracts.Service.Create($"Fibra {speed}", "Internet de fibra óptica", speed, 25m, ["ONT"]).WithId(id);

    private static Client NewClient() => Client.Register(
        PersonName.Create("Rosa", "firstName", "Los nombres"),
        PersonName.Create("Vera", "lastName", "Los apellidos"),
        Identification.Create("0912345678"),
        EmailAddress.Create("rosa@correo.com"),
        PhoneNumber.Create("0991112233"),
        AddressLine.Create("Av. Principal 123 y Secundaria", "address", "La dirección"),
        AddressLine.Create("Junto al parque central de la ciudad", "referenceAddress", "La referencia")).WithId(1);
}
