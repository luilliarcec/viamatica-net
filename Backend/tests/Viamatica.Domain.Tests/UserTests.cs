using Viamatica.Domain.Common;
using Viamatica.Domain.Identity;
using static Viamatica.Domain.Tests.TestData;

namespace Viamatica.Domain.Tests;

public sealed class UserTests
{
    private static readonly UserActor AdminActor = new(1, RoleCodes.Admin);
    private static readonly UserActor GestorActor = new(2, RoleCodes.Gestor);
    private static readonly UserActor CajeroActor = new(3, RoleCodes.Cajero);

    [Fact]
    public void Usuario_creado_por_administrador_queda_activo_y_aprobado()
    {
        var user = NewUser(Cajero, AdminActor);

        Assert.Equal(UserStatus.Active, user.StatusId);
        Assert.Equal(AdminActor.Id, user.ApprovedBy);
        Assert.Equal(Now, user.ApprovedAt);
        Assert.Equal(AdminActor.Id, user.CreatedBy);
    }

    [Fact]
    public void Usuario_creado_por_gestor_queda_pendiente_de_aprobacion()
    {
        var user = NewUser(Gestor, GestorActor);

        Assert.Equal(UserStatus.PendingApproval, user.StatusId);
        Assert.Null(user.ApprovedBy);
        var ex = Assert.Throws<DomainException>(user.EnsureCanLogin);
        Assert.Equal(DomainErrorKind.Forbidden, ex.Kind);
    }

    [Fact]
    public void Cajero_no_puede_crear_usuarios()
    {
        var ex = Assert.Throws<DomainException>(() => NewUser(Cajero, CajeroActor));
        Assert.Equal(DomainErrorKind.Forbidden, ex.Kind);
    }

    [Fact]
    public void Nadie_puede_crear_administradores()
    {
        var ex = Assert.Throws<DomainException>(() => NewUser(Admin, AdminActor));
        Assert.Equal(DomainErrorKind.Forbidden, ex.Kind);
    }

    [Fact]
    public void Solo_un_administrador_aprueba_usuarios_pendientes()
    {
        var user = NewUser(Cajero, GestorActor);

        Assert.Throws<DomainException>(() => user.Approve(GestorActor, Now));
        user.Approve(AdminActor, Now);

        Assert.Equal(UserStatus.Active, user.StatusId);
        Assert.Equal(AdminActor.Id, user.ApprovedBy);
        Assert.Throws<DomainException>(() => user.Approve(AdminActor, Now));
    }

    [Fact]
    public void Tercer_intento_fallido_bloquea_la_cuenta()
    {
        var user = NewUser(Cajero, AdminActor);

        Assert.False(user.RegisterFailedLogin());
        Assert.False(user.RegisterFailedLogin());
        Assert.True(user.RegisterFailedLogin());

        Assert.Equal(UserStatus.Blocked, user.StatusId);
        Assert.Throws<DomainException>(user.EnsureCanLogin);
    }

    [Fact]
    public void Inicio_exitoso_reinicia_el_contador_de_intentos()
    {
        var user = NewUser(Cajero, AdminActor);
        user.RegisterFailedLogin();
        user.RegisterFailedLogin();

        user.RegisterSuccessfulLogin(Now);
        Assert.False(user.RegisterFailedLogin());
        Assert.Equal(UserStatus.Active, user.StatusId);
    }

    [Fact]
    public void Restablecer_la_contrasena_desbloquea_la_cuenta()
    {
        var user = NewUser(Cajero, AdminActor);
        for (var i = 0; i < User.MaxFailedLoginAttempts; i++)
        {
            user.RegisterFailedLogin();
        }

        user.ChangePassword("nuevo-hash");

        Assert.Equal(UserStatus.Active, user.StatusId);
        Assert.Equal(0, user.FailedLoginAttempts);
    }

    [Fact]
    public void No_se_cambia_el_estado_de_un_usuario_pendiente()
    {
        var user = NewUser(Cajero, GestorActor);
        Assert.Throws<DomainException>(() => user.ChangeStatus(UserStatus.Active));
    }

    [Fact]
    public void Estado_invalido_es_error_de_validacion()
    {
        var user = NewUser(Cajero, AdminActor);
        var ex = Assert.Throws<DomainException>(() => user.ChangeStatus("XYZ"));
        Assert.Equal(DomainErrorKind.Validation, ex.Kind);
    }
}
