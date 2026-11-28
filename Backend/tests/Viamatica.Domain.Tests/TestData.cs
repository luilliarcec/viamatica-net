using System.Reflection;
using Viamatica.Domain.Common;
using Viamatica.Domain.Common.ValueObjects;
using Viamatica.Domain.Contracts;
using Viamatica.Domain.Customers;
using Viamatica.Domain.Identity;

namespace Viamatica.Domain.Tests;

internal static class TestData
{
    public static readonly DateTimeOffset Now = new(2026, 11, 28, 10, 0, 0, TimeSpan.FromHours(-5));

    public static readonly Role Admin = new(1, RoleCodes.Admin, "Administrador");
    public static readonly Role Gestor = new(2, RoleCodes.Gestor, "Gestor");
    public static readonly Role Cajero = new(3, RoleCodes.Cajero, "Cajero");

    public static T WithId<T, TId>(this T entity, TId id)
        where T : Entity<TId>
        where TId : notnull
    {
        typeof(Entity<TId>).GetProperty(nameof(Entity<TId>.Id))!.SetValue(entity, id);
        return entity;
    }

    public static User NewUser(Role role, UserActor creator, string username = "cajero01") =>
        User.Create(
            Username.Create(username),
            EmailAddress.Create($"{username}@viamatica.test"),
            Identification.Create("0912345678"),
            PersonName.Create("Ana", "firstName", "Los nombres"),
            PersonName.Create("Pérez", "lastName", "Los apellidos"),
            "hash",
            role,
            creator,
            Now);

    public static User ActiveCashier(int id, string username = "cajero01") =>
        NewUser(Cajero, new UserActor(1, RoleCodes.Admin), username).WithId(id);

    public static Client NewClient() =>
        Client.Register(
            PersonName.Create("Luis", "firstName", "Los nombres"),
            PersonName.Create("Arce", "lastName", "Los apellidos"),
            Identification.Create("0912345678"),
            EmailAddress.Create("cliente@correo.com"),
            PhoneNumber.Create("0991234567"),
            AddressLine.Create("Av. 9 de Octubre y Malecón", "address", "La dirección"),
            AddressLine.Create("Frente al parque del centro", "referenceAddress", "La referencia")).WithId(10);

    public static Service NewService(int id, int speed) =>
        Service.Create($"Fibra {speed}", $"Internet de fibra óptica {speed} Mbps", speed, 25.50m, ["Router WiFi 6", "ONT"]).WithId(id);

    public static PaymentMethod NewPaymentMethod(int id, string description) =>
        PaymentMethod.Create(description).WithId(id);

    private static T WithId<T>(this T entity, int id)
        where T : Entity<int> => entity.WithId<T, int>(id);
}
