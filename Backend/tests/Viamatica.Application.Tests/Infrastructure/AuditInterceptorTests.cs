using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Viamatica.Application.Tests.Fakes;
using Viamatica.Domain.CashManagement;
using Viamatica.Domain.Identity;
using Viamatica.Infrastructure.Persistence;
using Viamatica.Infrastructure.Persistence.Interceptors;
using Viamatica.Infrastructure.Security;

namespace Viamatica.Application.Tests.Infrastructure;

public sealed class AuditInterceptorTests
{
    [Fact]
    public async Task Eliminar_una_entidad_la_marca_como_eliminada_con_auditoria()
    {
        var clock = new FakeClock();
        await using var db = NewContext(new FakeCurrentUser(7, RoleCodes.Gestor), clock);
        var cash = Cash.Create("Caja 9");
        db.Cashes.Add(cash);
        await db.SaveChangesAsync();

        Assert.Equal(7, cash.CreatedBy);
        Assert.Equal(clock.Now, cash.CreatedAt);

        db.Cashes.Remove(cash);
        await db.SaveChangesAsync();

        Assert.True(cash.IsDeleted);
        Assert.Equal(7, cash.DeletedBy);
        Assert.Empty(await db.Cashes.ToListAsync());
        Assert.Single(await db.Cashes.IgnoreQueryFilters().ToListAsync());
    }

    [Fact]
    public async Task Quitar_un_cajero_de_la_caja_es_eliminacion_logica()
    {
        await using var db = NewContext(new FakeCurrentUser(1, RoleCodes.Admin), new FakeClock());
        db.Roles.Add(Builders.Cajero);
        var cashier = Builders.User(10, Builders.Cajero, "cajero10");
        db.Users.Add(cashier);
        var cash = Cash.Create("Caja 1");
        db.Cashes.Add(cash);
        await db.SaveChangesAsync();
        cash.AssignUser(cashier);
        await db.SaveChangesAsync();

        cash.UnassignUser(10);
        await db.SaveChangesAsync();

        var assignment = await db.UserCashes.IgnoreQueryFilters().SingleAsync();
        Assert.True(assignment.IsDeleted);
        Assert.Empty(await db.UserCashes.ToListAsync());
    }

    private static AppDbContext NewContext(FakeCurrentUser user, FakeClock clock)
    {
        var keys = Options.Create(new EncryptionOptions
        {
            DataKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
            BlindIndexKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
        });
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .AddInterceptors(new AuditSaveChangesInterceptor(user, clock, NullLogger<AuditSaveChangesInterceptor>.Instance))
            .Options;
        return new AppDbContext(options, new AesGcmFieldEncryptor(keys), new HmacBlindIndexer(keys));
    }
}
