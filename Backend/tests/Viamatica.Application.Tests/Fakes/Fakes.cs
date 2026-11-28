using System.Reflection;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Viamatica.Application;
using Viamatica.Application.Abstractions;
using Viamatica.Domain.Common;
using Viamatica.Domain.Common.ValueObjects;
using Viamatica.Domain.Identity;

namespace Viamatica.Application.Tests.Fakes;

internal sealed class FakeCurrentUser(int id, string roleCode) : ICurrentUser
{
    public bool IsAuthenticated => true;
    public int Id { get; set; } = id;
    public string RoleCode { get; set; } = roleCode;
    public Guid SessionId { get; set; } = Guid.NewGuid();
    public string? IpAddress => "127.0.0.1";
    public string? UserAgent => "tests";
}

internal sealed class FakeClock : IClock
{
    public DateTimeOffset Now { get; set; } = new(2026, 11, 28, 10, 0, 0, TimeSpan.FromHours(-5));

    public DateOnly Today => DateOnly.FromDateTime(Now.DateTime);

    public (DateTimeOffset Start, DateTimeOffset End) DayRange(DateOnly from, DateOnly to) =>
        (new DateTimeOffset(from.ToDateTime(TimeOnly.MinValue), Now.Offset), new DateTimeOffset(to.AddDays(1).ToDateTime(TimeOnly.MinValue), Now.Offset));
}

internal static class Validators
{
    private static readonly ServiceProvider Provider = new ServiceCollection().AddApplication().BuildServiceProvider();

    public static IValidator<T> For<T>() => Provider.GetRequiredService<IValidator<T>>();
}

internal static class Builders
{
    public static readonly Role Admin = new(1, RoleCodes.Admin, "Administrador");
    public static readonly Role Gestor = new(2, RoleCodes.Gestor, "Gestor");
    public static readonly Role Cajero = new(3, RoleCodes.Cajero, "Cajero");

    public static T WithId<T>(this T entity, int id)
        where T : Entity<int>
    {
        typeof(Entity<int>).GetProperty(nameof(Entity<int>.Id), BindingFlags.Public | BindingFlags.Instance)!.SetValue(entity, id);
        return entity;
    }

    public static User User(int id, Role role, string username, string passwordHash = "hash", int creatorId = 1, string creatorRole = RoleCodes.Admin) =>
        Domain.Identity.User.Create(
            Username.Create(username),
            EmailAddress.Create($"{username}@viamatica.test"),
            Identification.Create($"09{id:D8}"),
            PersonName.Create("Ana", "firstName", "Los nombres"),
            PersonName.Create("Pérez", "lastName", "Los apellidos"),
            passwordHash,
            role,
            new UserActor(creatorId, creatorRole),
            new DateTimeOffset(2026, 11, 1, 8, 0, 0, TimeSpan.FromHours(-5))).WithId(id);
}
