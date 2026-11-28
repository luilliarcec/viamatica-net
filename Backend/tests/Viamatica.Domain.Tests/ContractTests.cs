using Viamatica.Domain.Common;
using Viamatica.Domain.Contracts;
using static Viamatica.Domain.Tests.TestData;

namespace Viamatica.Domain.Tests;

public sealed class ContractTests
{
    private static Contract NewContract() =>
        Contract.Create(NewClient(), NewService(1, 100), NewPaymentMethod(1, "Efectivo"), Now).WithId(50);

    [Fact]
    public void Nuevo_contrato_queda_vigente_por_12_meses()
    {
        var contract = NewContract();

        Assert.Equal(ContractStatus.Active, contract.StatusId);
        Assert.Equal(Now, contract.StartDate);
        Assert.Equal(Now.AddMonths(12), contract.EndDate);
    }

    [Fact]
    public void Cambio_de_servicio_sustituye_el_contrato_y_mantiene_la_fecha_fin()
    {
        var contract = NewContract();
        var originalEnd = contract.EndDate;

        var renewed = contract.ChangeService(NewService(2, 300), Now.AddMonths(2));

        Assert.Equal(ContractStatus.Replaced, contract.StatusId);
        Assert.Equal(ContractStatus.Renewed, renewed.StatusId);
        Assert.Equal(2, renewed.ServiceId);
        Assert.Equal(originalEnd, renewed.EndDate);
        Assert.Equal(contract.PaymentMethodId, renewed.PaymentMethodId);
        Assert.Equal(contract.Id, renewed.PreviousContractId);
        Assert.True(renewed.IsActive);
    }

    [Fact]
    public void Cambio_al_mismo_servicio_es_invalido()
    {
        var ex = Assert.Throws<DomainException>(() => NewContract().ChangeService(NewService(1, 100), Now));
        Assert.Equal(DomainErrorKind.Validation, ex.Kind);
    }

    [Fact]
    public void Cancelacion_actualiza_estado_y_fecha_fin()
    {
        var contract = NewContract();
        var cancelledAt = Now.AddMonths(3);

        contract.Cancel(cancelledAt);

        Assert.Equal(ContractStatus.Cancelled, contract.StatusId);
        Assert.Equal(cancelledAt, contract.EndDate);
        Assert.Throws<DomainException>(() => contract.Cancel(cancelledAt));
    }

    [Fact]
    public void Cambio_de_forma_de_pago_conserva_estado_y_fechas()
    {
        var contract = NewContract();
        var (start, end) = (contract.StartDate, contract.EndDate);

        contract.ChangePaymentMethod(NewPaymentMethod(2, "Tarjeta de crédito"));

        Assert.Equal(2, contract.PaymentMethodId);
        Assert.Equal(ContractStatus.Active, contract.StatusId);
        Assert.Equal((start, end), (contract.StartDate, contract.EndDate));
    }

    [Fact]
    public void Contrato_sustituido_no_se_modifica()
    {
        var contract = NewContract();
        contract.ChangeService(NewService(2, 300), Now);

        Assert.Throws<DomainException>(() => contract.ChangePaymentMethod(NewPaymentMethod(2, "Tarjeta")));
        Assert.Throws<DomainException>(() => contract.Cancel(Now));
    }

    [Fact]
    public void Cliente_inactivo_no_puede_contratar()
    {
        var client = NewClient();
        client.ChangeStatus("INA");

        Assert.Throws<DomainException>(() => Contract.Create(client, NewService(1, 100), NewPaymentMethod(1, "Efectivo"), Now));
    }

    [Fact]
    public void No_se_registra_pago_de_un_contrato_cancelado()
    {
        var contract = NewContract();
        contract.Cancel(Now);

        var ex = Assert.Throws<DomainException>(() => Payment.Register(contract, 25.50m, null, null, 10, Now));
        Assert.Equal(DomainErrorKind.Conflict, ex.Kind);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(10.555)]
    public void Monto_invalido(decimal amount) =>
        Assert.Throws<DomainException>(() => Payment.Register(NewContract(), amount, null, null, 10, Now));

    [Fact]
    public void Pago_usa_la_forma_de_pago_del_contrato_por_defecto()
    {
        var payment = Payment.Register(NewContract(), 25.50m, null, "  REC-001 ", 10, Now);

        Assert.Equal(1, payment.PaymentMethodId);
        Assert.Equal("REC-001", payment.Reference);
        Assert.Equal(10, payment.ClientId);
    }
}
