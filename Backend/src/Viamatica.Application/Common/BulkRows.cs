using Viamatica.Domain.Common;

namespace Viamatica.Application.Common;

/// <summary>Utilidades de la carga masiva: límites y lectura de columnas por nombre.</summary>
public static class BulkRows
{
    public const long MaxFileBytes = 2 * 1024 * 1024;
    public const int MaxRows = 1000;

    private static readonly string[] AllowedExtensions = [".xlsx", ".csv"];

    public static Error? ValidateFile(UploadedFile file)
    {
        var extension = Path.GetExtension(file.FileName);
        if (!AllowedExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
        {
            return Error.Validation("bulk.extension", "El archivo debe ser .xlsx o .csv.");
        }

        if (file.Length is 0 or > MaxFileBytes)
        {
            return Error.Validation("bulk.size", "El archivo está vacío o supera los 2 MB.");
        }

        return null;
    }

    /// <summary>Valor de la primera columna presente entre <paramref name="aliases"/> (encabezados en español o inglés).</summary>
    public static string Get(this IReadOnlyDictionary<string, string?> row, params string[] aliases)
    {
        foreach (var alias in aliases)
        {
            if (row.TryGetValue(alias, out var value) && value is not null)
            {
                return value.Trim();
            }
        }

        return string.Empty;
    }

    /// <summary>Procesa cada fila con <paramref name="processRow"/> y reúne los errores sin detener la carga.</summary>
    public static async Task<BulkUploadResult> ProcessAsync(
        IReadOnlyList<IReadOnlyDictionary<string, string?>> rows,
        Func<IReadOnlyDictionary<string, string?>, Task<Result>> processRow)
    {
        if (rows.Count > MaxRows)
        {
            return new BulkUploadResult(rows.Count, 0, rows.Count, [new BulkRowError(0, $"El archivo supera el máximo de {MaxRows} filas.")]);
        }

        var errors = new List<BulkRowError>();
        var created = 0;
        for (var index = 0; index < rows.Count; index++)
        {
            var rowNumber = index + 2; // fila 1 = encabezados
            try
            {
                var result = await processRow(rows[index]).ConfigureAwait(false);
                if (result.IsSuccess)
                {
                    created++;
                }
                else
                {
                    errors.Add(new BulkRowError(rowNumber, Describe(result.Error!)));
                }
            }
            catch (DomainException ex)
            {
                errors.Add(new BulkRowError(rowNumber, ex.Message));
            }
        }

        return new BulkUploadResult(rows.Count, created, errors.Count, errors);
    }

    private static string Describe(Error error) =>
        error.Details is { Count: > 0 }
            ? string.Join(" ", error.Details.SelectMany(d => d.Value))
            : error.Message;
}
