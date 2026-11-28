using System.Text.RegularExpressions;

namespace Viamatica.Domain.Common.ValueObjects;

/// <summary>Nombres o apellidos: letras (con tildes), espacios, apóstrofos y guiones; hasta 50 caracteres.</summary>
public sealed partial record PersonName
{
    public const int MaxLength = 50;

    private PersonName(string value) => Value = value;

    public string Value { get; }

    public static string? Validate(string? value, string label)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return $"{label} son obligatorios.";
        }

        var trimmed = value.Trim();
        if (trimmed.Length > MaxLength)
        {
            return $"{label} no pueden superar {MaxLength} caracteres.";
        }

        return Pattern().IsMatch(trimmed) ? null : $"{label} solo pueden contener letras y espacios.";
    }

    public static PersonName Create(string? value, string field, string label) =>
        new(Rules.Ensure(value, v => Validate(v, label), "name.invalid", field));

    public override string ToString() => Value;

    [GeneratedRegex(@"^\p{L}[\p{L} '.\-]*$", RegexOptions.CultureInvariant)]
    private static partial Regex Pattern();
}
