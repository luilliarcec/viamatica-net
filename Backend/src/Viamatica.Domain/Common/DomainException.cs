namespace Viamatica.Domain.Common;

/// <summary>Tipo de regla de negocio violada; la API lo traduce a un código HTTP.</summary>
public enum DomainErrorKind
{
    /// <summary>Dato con formato o valor inválido (400).</summary>
    Validation,

    /// <summary>La operación choca con el estado actual (409).</summary>
    Conflict,

    /// <summary>El actor no puede realizar la operación (403).</summary>
    Forbidden,
}

/// <summary>Violación de una invariante del dominio.</summary>
public sealed class DomainException : Exception
{
    public DomainException(string code, string message, DomainErrorKind kind = DomainErrorKind.Conflict, string? field = null)
        : base(message)
    {
        Code = code;
        Kind = kind;
        Field = field;
    }

    public string Code { get; }
    public DomainErrorKind Kind { get; }
    public string? Field { get; }

    public static DomainException Validation(string code, string message, string field) =>
        new(code, message, DomainErrorKind.Validation, field);

    public static DomainException Conflict(string code, string message) =>
        new(code, message, DomainErrorKind.Conflict);

    public static DomainException Forbidden(string code, string message) =>
        new(code, message, DomainErrorKind.Forbidden);
}
