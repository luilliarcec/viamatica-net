using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Viamatica.Domain.Common;

namespace Viamatica.Api.Http;

/// <summary>
/// Manejo central de excepciones: las reglas de dominio violadas responden 400/403/409 y se registran como alerta;
/// lo no controlado se registra como error y responde 500 sin detalles internos.
/// </summary>
internal sealed class GlobalExceptionHandler(IProblemDetailsService problemDetails, ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    private const int UniqueIndexViolation = 2601;
    private const int UniqueConstraintViolation = 2627;

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var problem = exception switch
        {
            DomainException domain => FromDomain(domain),
            DbUpdateConcurrencyException => Problem(StatusCodes.Status409Conflict, "concurrency", "El registro fue modificado por otro usuario. Actualice e intente de nuevo."),
            DbUpdateException { InnerException: SqlException { Number: UniqueIndexViolation or UniqueConstraintViolation } } =>
                Problem(StatusCodes.Status409Conflict, "duplicated", "Ya existe un registro con esos datos."),
            BadHttpRequestException bad => Problem(bad.StatusCode, "bad_request", "La solicitud no tiene un formato válido."),
            _ => null,
        };

        if (problem is null)
        {
            logger.LogError(exception, "Error no controlado en {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);
            problem = Problem(StatusCodes.Status500InternalServerError, "internal_error", "Ocurrió un error inesperado. Intente nuevamente más tarde.");
        }
        else
        {
            logger.LogWarning("Alerta {Status} en {Method} {Path}: {Message}", problem.Status, httpContext.Request.Method, httpContext.Request.Path, exception.Message);
        }

        httpContext.Response.StatusCode = problem.Status!.Value;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception,
        });
    }

    private static ProblemDetails FromDomain(DomainException exception)
    {
        var status = exception.Kind switch
        {
            DomainErrorKind.Validation => StatusCodes.Status400BadRequest,
            DomainErrorKind.Forbidden => StatusCodes.Status403Forbidden,
            _ => StatusCodes.Status409Conflict,
        };

        if (exception.Kind == DomainErrorKind.Validation && exception.Field is not null)
        {
            var validation = new HttpValidationProblemDetails(new Dictionary<string, string[]>(StringComparer.Ordinal) { [exception.Field] = [exception.Message] })
            {
                Status = status,
                Title = ProblemTitles.For(status),
                Detail = exception.Message,
            };
            validation.Extensions["code"] = exception.Code;
            return validation;
        }

        return Problem(status, exception.Code, exception.Message);
    }

    private static ProblemDetails Problem(int status, string code, string detail)
    {
        var problem = new ProblemDetails { Status = status, Title = ProblemTitles.For(status), Detail = detail };
        problem.Extensions["code"] = code;
        return problem;
    }
}
