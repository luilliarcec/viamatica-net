using Viamatica.Domain.Common;

namespace Viamatica.Domain.Customers;

/// <summary>Dirección o referencia de la dirección: entre 20 y 100 caracteres.</summary>
public sealed record AddressLine
{
    public const int MinLength = 20;
    public const int MaxLength = 100;

    private AddressLine(string value) => Value = value;

    public string Value { get; }

    public static string? Validate(string? value, string label)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return $"{label} es obligatoria.";
        }

        var length = value.Trim().Length;
        return length is < MinLength or > MaxLength
            ? $"{label} debe tener entre {MinLength} y {MaxLength} caracteres."
            : null;
    }

    public static AddressLine Create(string? value, string field, string label) =>
        new(Rules.Ensure(value, v => Validate(v, label), "client.address.invalid", field));

    public override string ToString() => Value;
}
