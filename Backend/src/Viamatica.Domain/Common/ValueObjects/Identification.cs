using System.Text.RegularExpressions;

namespace Viamatica.Domain.Common.ValueObjects;

/// <summary>Número de identificación (cédula o RUC): solo dígitos, de 10 a 13.</summary>
public sealed partial record Identification
{
    public const int MinLength = 10;
    public const int MaxLength = 13;

    private Identification(string value) => Value = value;

    public string Value { get; }

    public static string? Validate(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "La identificación es obligatoria.";
        }

        var trimmed = value.Trim();
        if (!Digits().IsMatch(trimmed))
        {
            return "La identificación solo puede contener números.";
        }

        return trimmed.Length is < MinLength or > MaxLength
            ? $"La identificación debe tener entre {MinLength} y {MaxLength} dígitos."
            : null;
    }

    public static Identification Create(string? value, string field = "identification") =>
        new(Rules.Ensure(value, Validate, "identification.invalid", field));

    public override string ToString() => Value;

    [GeneratedRegex("^[0-9]+$", RegexOptions.CultureInvariant)]
    private static partial Regex Digits();
}
