using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Viamatica.Api.Configuration;

/// <summary>Agrega el esquema Bearer al documento OpenAPI para poder autenticarse desde Swagger UI.</summary>
internal sealed class BearerSecuritySchemeTransformer : IOpenApiDocumentTransformer
{
    private const string SchemeName = "Bearer";

    public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
    {
        document.Info = new OpenApiInfo
        {
            Title = "Viamatica - API de gestión de caja",
            Version = "v1",
            Description = "API REST (DDD) para la gestión de cajas, turnos, clientes y contratos de un proveedor de internet. "
                + "Inicie sesión en POST /api/auth/login y use el accessToken (JWT cifrado, JWE) con el botón Authorize.",
        };

        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes = new Dictionary<string, IOpenApiSecurityScheme>(StringComparer.Ordinal)
        {
            [SchemeName] = new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWE",
                In = ParameterLocation.Header,
                Description = "Token devuelto por /api/auth/login.",
            },
        };

        foreach (var operation in document.Paths.Values.SelectMany(path => path.Operations ?? []))
        {
            operation.Value.Security ??= [];
            operation.Value.Security.Add(new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference(SchemeName, document)] = [] });
        }

        return Task.CompletedTask;
    }
}
