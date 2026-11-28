using FluentValidation;
using FluentValidation.Results;

namespace Viamatica.Application.Common;

public static class ValidationExtensions
{
    /// <summary>Valida la petición y devuelve un <see cref="Error"/> con los mensajes por campo, o <c>null</c> si es válida.</summary>
    public static async Task<Error?> ValidateRequestAsync<T>(this IValidator<T> validator, T request, CancellationToken cancellationToken)
    {
        var result = await validator.ValidateAsync(request, cancellationToken).ConfigureAwait(false);
        return result.IsValid ? null : ToError(result);
    }

    public static Error ToError(ValidationResult result)
    {
        var details = result.Errors
            .GroupBy(e => ToCamelCase(e.PropertyName), StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct(StringComparer.Ordinal).ToArray(), StringComparer.Ordinal);

        return Error.Validation("Hay datos inválidos en la solicitud.", details);
    }

    /// <summary>Usa una regla de value object (<c>Validate</c> que devuelve el mensaje o null) como regla de FluentValidation.</summary>
    public static IRuleBuilderOptionsConditions<T, string> Satisfies<T>(this IRuleBuilder<T, string> rule, Func<string?, string?> domainRule) =>
        rule.Custom((value, context) =>
        {
            var error = domainRule(value);
            if (error is not null)
            {
                context.AddFailure(error);
            }
        });

    private static string ToCamelCase(string name) =>
        string.IsNullOrEmpty(name) ? name : string.Concat(char.ToLowerInvariant(name[0]).ToString(), name[1..]);
}
