using System.Text.RegularExpressions;
using Viamatica.Domain.Common;

namespace Viamatica.Domain.Identity;

/// <summary>Nombre de usuario: 8 a 20 caracteres, solo letras y números, con al menos una letra y un número.</summary>
public sealed partial record Username
{
    public const int MinLength = 8;
    public const int MaxLength = 20;

    private Username(string value) => Value = value;

    public string Value { get; }

    public static string? Validate(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "El nombre de usuario es obligatorio.";
        }

        var trimmed = value.Trim();
        if (trimmed.Length is < MinLength or > MaxLength)
        {
            return $"El nombre de usuario debe tener entre {MinLength} y {MaxLength} caracteres.";
        }

        if (!AlphaNumeric().IsMatch(trimmed))
        {
            return "El nombre de usuario solo puede contener letras y números, sin caracteres especiales.";
        }

        if (!HasLetter().IsMatch(trimmed) || !HasDigit().IsMatch(trimmed))
        {
            return "El nombre de usuario debe tener letras y al menos un número.";
        }

        return null;
    }

    public static Username Create(string? value) =>
        new(Rules.Ensure(value, Validate, "user.username.invalid", "username"));

    public override string ToString() => Value;

    [GeneratedRegex("^[A-Za-z0-9]+$", RegexOptions.CultureInvariant)]
    private static partial Regex AlphaNumeric();

    [GeneratedRegex("[A-Za-z]", RegexOptions.CultureInvariant)]
    private static partial Regex HasLetter();

    [GeneratedRegex("[0-9]", RegexOptions.CultureInvariant)]
    private static partial Regex HasDigit();
}
