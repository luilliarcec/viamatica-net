namespace Viamatica.Application.Common;

public enum ErrorType
{
    Validation,
    NotFound,
    Conflict,
    Forbidden,
    Unauthorized,
}

/// <summary>Error esperado de un caso de uso. <see cref="Details"/> agrupa mensajes por campo.</summary>
public sealed record Error(string Code, string Message, ErrorType Type, IReadOnlyDictionary<string, string[]>? Details = null)
{
    public static Error Validation(string message, IReadOnlyDictionary<string, string[]> details) =>
        new("validation", message, ErrorType.Validation, details);

    public static Error Validation(string code, string message) => new(code, message, ErrorType.Validation);

    public static Error NotFound(string entity) => new($"{entity}.not_found", $"No se encontró {Articles.For(entity)}.", ErrorType.NotFound);

    public static Error Conflict(string code, string message) => new(code, message, ErrorType.Conflict);

    public static Error Forbidden(string code, string message) => new(code, message, ErrorType.Forbidden);

    public static Error Unauthorized(string code, string message) => new(code, message, ErrorType.Unauthorized);

    private static class Articles
    {
        private static readonly Dictionary<string, string> Names = new(StringComparer.Ordinal)
        {
            ["user"] = "el usuario",
            ["client"] = "el cliente",
            ["cash"] = "la caja",
            ["turn"] = "el turno",
            ["attention"] = "la atención",
            ["service"] = "el servicio",
            ["payment_method"] = "la forma de pago",
            ["contract"] = "el contrato",
            ["payment"] = "el pago",
            ["role"] = "el rol",
            ["attention_type"] = "el tipo de atención",
        };

        public static string For(string entity) => Names.GetValueOrDefault(entity, "el recurso");
    }
}

/// <summary>Resultado de un caso de uso sin valor de retorno.</summary>
public class Result
{
    protected Result(Error? error) => Error = error;

    public Error? Error { get; }

    public bool IsSuccess => Error is null;

    public static Result Success() => new(null);

    public static implicit operator Result(Error error) => new(error);
}

/// <summary>Resultado de un caso de uso con valor.</summary>
public sealed class Result<T> : Result
{
    private readonly T? _value;

    private Result(T? value, Error? error)
        : base(error) => _value = value;

    public T Value => IsSuccess ? _value! : throw new InvalidOperationException("No se puede leer el valor de un resultado fallido.");

    public static implicit operator Result<T>(T value) => new(value, null);

    public static implicit operator Result<T>(Error error) => new(default, error);
}
