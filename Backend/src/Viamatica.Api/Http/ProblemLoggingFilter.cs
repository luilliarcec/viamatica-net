using Microsoft.AspNetCore.Http.HttpResults;

namespace Viamatica.Api.Http;

/// <summary>Registra como alerta las respuestas de acceso denegado y de conflicto devueltas por los casos de uso.</summary>
internal sealed class ProblemLoggingFilter(ILogger<ProblemLoggingFilter> logger) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var result = await next(context);
        if (result is ProblemHttpResult { StatusCode: StatusCodes.Status401Unauthorized or StatusCodes.Status403Forbidden or StatusCodes.Status409Conflict } problem)
        {
            var request = context.HttpContext.Request;
            logger.LogWarning(
                "Alerta {Status} en {Method} {Path}: {Detail}",
                problem.StatusCode,
                request.Method,
                request.Path,
                problem.ProblemDetails.Detail);
        }

        return result;
    }
}
