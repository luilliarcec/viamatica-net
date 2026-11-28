using Viamatica.Domain.Common;

namespace Viamatica.Domain.Identity;

/// <summary>
/// Regla de contraseña: 8 a 30 caracteres, al menos un número y una letra mayúscula.
/// No es un value object porque la contraseña en claro nunca se guarda: solo su hash.
/// </summary>
public static class PasswordPolicy
{
    public const int MinLength = 8;
    public const int MaxLength = 30;

    public static string? Validate(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return "La contraseña es obligatoria.";
        }

        if (value.Length is < MinLength or > MaxLength)
        {
            return $"La contraseña debe tener entre {MinLength} y {MaxLength} caracteres.";
        }

        if (!value.Any(char.IsDigit))
        {
            return "La contraseña debe tener al menos un número.";
        }

        return value.Any(char.IsUpper) ? null : "La contraseña debe tener al menos una letra mayúscula.";
    }

    public static void EnsureValid(string? value, string field = "password")
    {
        var error = Validate(value);
        if (error is not null)
        {
            throw DomainException.Validation("user.password.invalid", error, field);
        }
    }
}
