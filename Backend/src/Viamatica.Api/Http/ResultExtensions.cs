using Viamatica.Application.Common;

namespace Viamatica.Api.Http;

/// <summary>Traduce los resultados de los casos de uso a respuestas HTTP (errores como ProblemDetails RFC 7807).</summary>
internal static class ResultExtensions
{
    public static IResult ToOk<T>(this Result<T> result) =>
        result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error!.ToProblem();

    public static IResult ToCreated<T>(this Result<T> result, Func<T, string> location) =>
        result.IsSuccess ? TypedResults.Created(location(result.Value), result.Value) : result.Error!.ToProblem();

    public static IResult ToNoContent(this Result result) =>
        result.IsSuccess ? TypedResults.NoContent() : result.Error!.ToProblem();

    public static IResult ToAccepted(this Result result) =>
        result.IsSuccess ? TypedResults.Accepted((string?)null) : result.Error!.ToProblem();

    public static IResult ToProblem(this Error error)
    {
        var status = error.Type switch
        {
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            _ => StatusCodes.Status500InternalServerError,
        };

        var extensions = new Dictionary<string, object?>(StringComparer.Ordinal) { ["code"] = error.Code };
        return error.Details is { Count: > 0 }
            ? TypedResults.ValidationProblem(error.Details, error.Message, title: ProblemTitles.For(status), extensions: extensions)
            : TypedResults.Problem(error.Message, statusCode: status, title: ProblemTitles.For(status), extensions: extensions);
    }
}

internal static class ProblemTitles
{
    public static string For(int status) => status switch
    {
        StatusCodes.Status400BadRequest => "Solicitud inválida",
        StatusCodes.Status401Unauthorized => "No autenticado",
        StatusCodes.Status403Forbidden => "Acceso denegado",
        StatusCodes.Status404NotFound => "No encontrado",
        StatusCodes.Status409Conflict => "Conflicto",
        StatusCodes.Status429TooManyRequests => "Demasiadas solicitudes",
        _ => "Error interno",
    };
}
