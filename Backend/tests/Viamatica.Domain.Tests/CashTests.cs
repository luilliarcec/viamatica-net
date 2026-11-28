using Viamatica.Domain.CashManagement;
using Viamatica.Domain.Common;
using Viamatica.Domain.Identity;
using static Viamatica.Domain.Tests.TestData;

namespace Viamatica.Domain.Tests;

public sealed class CashTests
{
    private static Cash NewCash() => Cash.Create("Caja 1").WithId(1);

    [Fact]
    public void Una_caja_admite_maximo_dos_cajeros()
    {
        var cash = NewCash();
        cash.AssignUser(ActiveCashier(10, "cajero01"));
        cash.AssignUser(ActiveCashier(11, "cajero02"));

        var ex = Assert.Throws<DomainException>(() => cash.AssignUser(ActiveCashier(12, "cajero03")));
        Assert.Equal("cash.assign.max_users", ex.Code);
        Assert.Equal(DomainErrorKind.Conflict, ex.Kind);
    }

    [Fact]
    public void Solo_se_asignan_cajeros()
    {
        var gestor = NewUser(Gestor, new UserActor(1, RoleCodes.Admin), "gestor01").WithId(20);
        var ex = Assert.Throws<DomainException>(() => NewCash().AssignUser(gestor));
        Assert.Equal(DomainErrorKind.Validation, ex.Kind);
    }

    [Fact]
    public void Dos_cajeros_no_pueden_tener_la_caja_abierta_a_la_vez()
    {
        var cash = NewCash();
        cash.AssignUser(ActiveCashier(10, "cajero01"));
        cash.AssignUser(ActiveCashier(11, "cajero02"));

        cash.Open(10, currentHolderHasActiveSession: false, Now);
        var ex = Assert.Throws<DomainException>(() => cash.Open(11, currentHolderHasActiveSession: true, Now));

        Assert.Equal("cash.in_use_by_other", ex.Code);
        Assert.Equal(10, cash.CurrentUserId);
    }

    [Fact]
    public void Al_cerrar_la_caja_el_otro_cajero_puede_abrirla()
    {
        var cash = NewCash();
        cash.AssignUser(ActiveCashier(10, "cajero01"));
        cash.AssignUser(ActiveCashier(11, "cajero02"));
        cash.Open(10, false, Now);

        cash.Close(10);
        cash.Open(11, false, Now);

        Assert.Equal(11, cash.CurrentUserId);
    }

    [Fact]
    public void Caja_retenida_por_una_sesion_vencida_se_puede_tomar()
    {
        var cash = NewCash();
        cash.AssignUser(ActiveCashier(10, "cajero01"));
        cash.AssignUser(ActiveCashier(11, "cajero02"));
        cash.Open(10, false, Now);

        cash.Open(11, currentHolderHasActiveSession: false, Now);

        Assert.Equal(11, cash.CurrentUserId);
    }

    [Fact]
    public void Cajero_no_asignado_no_puede_abrir_la_caja()
    {
        var ex = Assert.Throws<DomainException>(() => NewCash().Open(99, false, Now));
        Assert.Equal(DomainErrorKind.Forbidden, ex.Kind);
    }

    [Fact]
    public void No_se_desactiva_ni_elimina_una_caja_abierta()
    {
        var cash = NewCash();
        cash.AssignUser(ActiveCashier(10));
        cash.Open(10, false, Now);

        Assert.Throws<DomainException>(() => cash.Update("Caja 1", isActive: false));
        Assert.Throws<DomainException>(cash.EnsureCanBeDeleted);
    }

    [Fact]
    public void Atender_requiere_tener_abierta_la_caja_del_turno()
    {
        var cash = NewCash();
        cash.AssignUser(ActiveCashier(10, "cajero01"));
        cash.AssignUser(ActiveCashier(11, "cajero02"));
        cash.Open(10, false, Now);
        var turn = Turn.Assign(TurnCode.From("AC", 1), cash, new AttentionType("AC", "Atención al cliente"), 2, Now);

        var ex = Assert.Throws<DomainException>(() => Attention.Start(turn, cash, clientId: 5, cashierId: 11, Now));
        Assert.Equal(DomainErrorKind.Forbidden, ex.Kind);

        var attention = Attention.Start(turn, cash, clientId: 5, cashierId: 10, Now);
        Assert.Equal(TurnStatus.InAttention, turn.Status);

        attention.Finish(attended: true, "Pago registrado", cashierId: 10, Now.AddMinutes(5));
        Assert.Equal(TurnStatus.Attended, turn.Status);
        Assert.Equal(AttentionStatus.Attended, attention.StatusId);
    }

    [Fact]
    public void Turno_atendido_no_se_elimina_ni_reasigna()
    {
        var cash = NewCash();
        cash.AssignUser(ActiveCashier(10));
        cash.Open(10, false, Now);
        var turn = Turn.Assign(TurnCode.From("PS", 1), cash, new AttentionType("PS", "Pago de servicio"), 2, Now);
        Attention.Start(turn, cash, 5, 10, Now).Finish(true, null, 10, Now);

        Assert.Throws<DomainException>(turn.EnsureCanBeDeleted);
        Assert.Throws<DomainException>(() => turn.ReassignTo(cash));
    }

    [Fact]
    public void Turno_en_caja_inactiva_no_se_asigna()
    {
        var cash = NewCash();
        cash.Update("Caja 1", isActive: false);

        Assert.Throws<DomainException>(() =>
            Turn.Assign(TurnCode.From("AC", 1), cash, new AttentionType("AC", "Atención al cliente"), 2, Now));
    }
}
