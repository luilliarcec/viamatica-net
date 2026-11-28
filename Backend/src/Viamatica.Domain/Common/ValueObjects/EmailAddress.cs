using System.Text.RegularExpressions;

namespace Viamatica.Domain.Common.ValueObjects;

/// <summary>Correo electrónico válido, normalizado en minúsculas.</summary>
public sealed partial record EmailAddress
{
    public const int MaxLength = 120;

    private EmailAddress(string value) => Value = value;

    public string Value { get; }

    public static string? Validate(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "El correo es obligatorio.";
        }

        var trimmed = value.Trim();
        if (trimmed.Length > MaxLength)
        {
            return $"El correo no puede superar {MaxLength} caracteres.";
        }

        return Pattern().IsMatch(trimmed) ? null : "El correo no tiene un formato válido.";
    }

    public static EmailAddress Create(string? value, string field = "email") =>
        new(Rules.Ensure(value, Validate, "email.invalid", field).ToLowerInvariant());

    public override string ToString() => Value;

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]{2,}$", RegexOptions.CultureInvariant)]
    private static partial Regex Pattern();
}
