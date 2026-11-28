using Viamatica.Domain.Common;
using Viamatica.Domain.Common.ValueObjects;
using Viamatica.Domain.CashManagement;
using Viamatica.Domain.Customers;
using Viamatica.Domain.Identity;

namespace Viamatica.Domain.Tests;

public sealed class ValueObjectTests
{
    [Theory]
    [InlineData("cajero01")]
    [InlineData("Usuario2026")]
    [InlineData("abcdefghijklmnopqrs1")]
    public void Username_valido(string value) => Assert.Null(Username.Validate(value));

    [Theory]
    [InlineData("caje01", "entre 8 y 20")]
    [InlineData("abcdefghijklmnopqrst1", "entre 8 y 20")]
    [InlineData("cajero_01", "sin caracteres especiales")]
    [InlineData("cajerouno", "al menos un número")]
    [InlineData("12345678", "al menos un número")]
    public void Username_invalido(string value, string expected) =>
        Assert.Contains(expected, Username.Validate(value), StringComparison.Ordinal);

    [Theory]
    [InlineData("Clave1234", null)]
    [InlineData("clave1234", "mayúscula")]
    [InlineData("ClaveSegura", "número")]
    [InlineData("Cl4ve", "entre 8 y 30")]
    [InlineData("Clave12345678901234567890123456", "entre 8 y 30")]
    public void Password_reglas(string value, string? expected)
    {
        var error = PasswordPolicy.Validate(value);
        if (expected is null)
        {
            Assert.Null(error);
        }
        else
        {
            Assert.Contains(expected, error, StringComparison.Ordinal);
        }
    }

    [Theory]
    [InlineData("0912345678", null)]
    [InlineData("0912345678001", null)]
    [InlineData("091234567", "entre 10 y 13")]
    [InlineData("09123456780011", "entre 10 y 13")]
    [InlineData("09123A5678", "solo puede contener números")]
    public void Identificacion_reglas(string value, string? expected)
    {
        var error = Identification.Validate(value);
        if (expected is null)
        {
            Assert.Null(error);
        }
        else
        {
            Assert.Contains(expected, error, StringComparison.Ordinal);
        }
    }

    [Theory]
    [InlineData("0991234567", null)]
    [InlineData("0812345678", "empezar con 09")]
    [InlineData("099123456", "10 dígitos")]
    [InlineData("09912345a7", "solo puede contener números")]
    public void Telefono_reglas(string value, string? expected)
    {
        var error = PhoneNumber.Validate(value);
        if (expected is null)
        {
            Assert.Null(error);
        }
        else
        {
            Assert.Contains(expected, error, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Direccion_debe_tener_entre_20_y_100_caracteres()
    {
        Assert.NotNull(AddressLine.Validate("Calle 1", "La dirección"));
        Assert.NotNull(AddressLine.Validate(new string('a', 101), "La dirección"));
        Assert.Null(AddressLine.Validate("Av. Francisco de Orellana 123", "La dirección"));
    }

    [Fact]
    public void Correo_se_normaliza_en_minusculas()
    {
        Assert.Equal("ana@correo.com", EmailAddress.Create("  Ana@Correo.COM ").Value);
        Assert.Throws<DomainException>(() => EmailAddress.Create("correo-invalido"));
    }

    [Fact]
    public void Codigo_de_turno_tiene_2_letras_y_4_digitos()
    {
        Assert.Equal("AC0001", TurnCode.From("AC", 1).Value);
        Assert.Equal("PS0123", TurnCode.From("PS", 123).Value);
        Assert.Throws<DomainException>(() => TurnCode.From("AC", 10_000));
        Assert.Throws<DomainException>(() => TurnCode.Parse("A00001"));
    }
}
