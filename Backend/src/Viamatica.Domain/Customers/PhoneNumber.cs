using System.Text.RegularExpressions;
using Viamatica.Domain.Common;

namespace Viamatica.Domain.Customers;

/// <summary>Teléfono celular: 10 dígitos, solo números y empieza con 09.</summary>
public sealed partial record PhoneNumber
{
    public const int Length = 10;

    private PhoneNumber(string value) => Value = value;

    public string Value { get; }

    public static string? Validate(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "El teléfono es obligatorio.";
        }

        var trimmed = value.Trim();
        if (!Digits().IsMatch(trimmed))
        {
            return "El teléfono solo puede contener números.";
        }

        if (trimmed.Length != Length)
        {
            return $"El teléfono debe tener {Length} dígitos.";
        }

        return trimmed.StartsWith("09", StringComparison.Ordinal) ? null : "El teléfono debe empezar con 09.";
    }

    public static PhoneNumber Create(string? value) =>
        new(Rules.Ensure(value, Validate, "client.phone.invalid", "phoneNumber"));

    public override string ToString() => Value;

    [GeneratedRegex("^[0-9]+$", RegexOptions.CultureInvariant)]
    private static partial Regex Digits();
}
