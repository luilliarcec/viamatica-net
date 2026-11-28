namespace Viamatica.Domain.Common;

/// <summary>Helpers para que los value objects lancen errores de validación uniformes.</summary>
internal static class Rules
{
    public static string Ensure(string? value, Func<string?, string?> validate, string code, string field)
    {
        var error = validate(value);
        if (error is not null)
        {
            throw DomainException.Validation(code, error, field);
        }

        return value!.Trim();
    }

    public static string? Required(string? value, string label) =>
        string.IsNullOrWhiteSpace(value) ? $"{label} es obligatorio." : null;
}
