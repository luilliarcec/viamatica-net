using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Viamatica.Application.Abstractions;
using Viamatica.Domain.CashManagement;
using Viamatica.Domain.Common.ValueObjects;
using Viamatica.Domain.Contracts;
using Viamatica.Domain.Customers;
using Viamatica.Domain.Identity;

namespace Viamatica.Infrastructure.Persistence.Seed;

/// <summary>
/// Datos de demostración. Es idempotente: cada bloque solo se inserta si su tabla está vacía.
/// Los catálogos (roles, estados, tipos de atención, menú) se siembran con la migración.
/// </summary>
public sealed class DatabaseSeeder(AppDbContext db, IPasswordHasher passwordHasher, IClock clock, ILogger<DatabaseSeeder> logger)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        await SeedUsersAsync(cancellationToken);
        await SeedPaymentMethodsAsync(cancellationToken);
        await SeedServicesAsync(cancellationToken);
        await SeedCashesAsync(cancellationToken);
        await SeedClientsAsync(cancellationToken);
    }

    private async Task SeedUsersAsync(CancellationToken cancellationToken)
    {
        if (await db.Users.IgnoreQueryFilters().AnyAsync(cancellationToken))
        {
            return;
        }

        var roles = await db.Roles.ToDictionaryAsync(r => r.Code, cancellationToken);
        var now = clock.Now;

        var admin = User.CreateAdministrator(
            Username.Create("admin001"),
            EmailAddress.Create("admin@viamatica.local"),
            Identification.Create("0900000001"),
            Name("Administrador"),
            Name("General"),
            passwordHasher.Hash("Admin1234"),
            roles[RoleCodes.Admin],
            now);
        db.Users.Add(admin);
        await db.SaveChangesAsync(cancellationToken);

        var creator = new UserActor(admin.Id, RoleCodes.Admin);
        db.Users.AddRange(
            NewUser("gestor01", "gestor01@viamatica.local", "0900000002", "Gabriela", "Mendoza", "Gestor123", roles[RoleCodes.Gestor], creator, now),
            NewUser("cajero01", "cajero01@viamatica.local", "0900000003", "Carlos", "Vera", "Cajero123", roles[RoleCodes.Cajero], creator, now),
            NewUser("cajero02", "cajero02@viamatica.local", "0900000004", "Daniela", "Ríos", "Cajero123", roles[RoleCodes.Cajero], creator, now));
        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Usuarios de demostración creados (admin001, gestor01, cajero01, cajero02)");
    }

    private async Task SeedPaymentMethodsAsync(CancellationToken cancellationToken)
    {
        if (await db.PaymentMethods.IgnoreQueryFilters().AnyAsync(cancellationToken))
        {
            return;
        }

        db.PaymentMethods.AddRange(
            PaymentMethod.Create("Efectivo"),
            PaymentMethod.Create("Tarjeta de crédito"),
            PaymentMethod.Create("Débito bancario"),
            PaymentMethod.Create("Transferencia"));
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task SeedServicesAsync(CancellationToken cancellationToken)
    {
        if (await db.Services.IgnoreQueryFilters().AnyAsync(cancellationToken))
        {
            return;
        }

        db.Services.AddRange(
            Service.Create("Fibra 100", "Internet por fibra óptica de 100 Mbps simétricos", 100, 25.00m, ["Router WiFi 5", "ONT"]),
            Service.Create("Fibra 300", "Internet por fibra óptica de 300 Mbps simétricos", 300, 35.00m, ["Router WiFi 6", "ONT"]),
            Service.Create("Fibra 600", "Internet por fibra óptica de 600 Mbps con malla WiFi", 600, 45.00m, ["Router WiFi 6", "ONT", "Repetidor Mesh"]));
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task SeedCashesAsync(CancellationToken cancellationToken)
    {
        if (await db.Cashes.IgnoreQueryFilters().AnyAsync(cancellationToken))
        {
            return;
        }

        var cash1 = Cash.Create("Caja 1");
        db.Cashes.AddRange(cash1, Cash.Create("Caja 2"), Cash.Create("Caja 3"));
        await db.SaveChangesAsync(cancellationToken);

        var cashiers = await db.Users.Include(u => u.Role)
            .Where(u => u.Username == "cajero01" || u.Username == "cajero02")
            .ToListAsync(cancellationToken);
        foreach (var cashier in cashiers)
        {
            cash1.AssignUser(cashier);
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task SeedClientsAsync(CancellationToken cancellationToken)
    {
        if (await db.Clients.IgnoreQueryFilters().AnyAsync(cancellationToken))
        {
            return;
        }

        db.Clients.AddRange(
            NewClient("María José", "Andrade López", "0912345678", "maria.andrade@correo.com", "0991234567", "Av. 9 de Octubre 1234 y Boyacá", "Frente al Banco del Pacífico"),
            NewClient("Jorge Luis", "Cedeño Ruiz", "0923456789", "jorge.cedeno@correo.com", "0987654321", "Cdla. Kennedy Norte, Mz. 5 Villa 10", "Junto a la farmacia Cruz Azul"),
            NewClient("Ana Lucía", "Paredes Mora", "1712345678001", "ana.paredes@correo.com", "0976543210", "Calle Los Ceibos 456 y Av. del Bombero", "Edificio azul, segundo piso"));
        await db.SaveChangesAsync(cancellationToken);
    }

    private User NewUser(string username, string email, string identification, string firstName, string lastName, string password, Role role, UserActor creator, DateTimeOffset now) =>
        User.Create(
            Username.Create(username),
            EmailAddress.Create(email),
            Identification.Create(identification),
            Name(firstName),
            Name(lastName),
            passwordHasher.Hash(password),
            role,
            creator,
            now);

    private static Client NewClient(string firstName, string lastName, string identification, string email, string phone, string address, string reference) =>
        Client.Register(
            Name(firstName),
            Name(lastName),
            Identification.Create(identification),
            EmailAddress.Create(email),
            PhoneNumber.Create(phone),
            AddressLine.Create(address, "address", "La dirección"),
            AddressLine.Create(reference, "referenceAddress", "La referencia"));

    private static PersonName Name(string value) => PersonName.Create(value, "name", "El nombre");
}
