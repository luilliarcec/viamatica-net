using System.Globalization;
using System.Text;
using MiniExcelLibs;
using MiniExcelLibs.Csv;
using Viamatica.Application.Abstractions;
using Viamatica.Application.Common;

namespace Viamatica.Infrastructure.Files;

/// <summary>
/// Lee .xlsx y .csv (separados por coma o punto y coma) con encabezados en la primera fila.
/// Los encabezados se normalizan: minúsculas y sin tildes ("Identificación" → "identificacion").
/// </summary>
public sealed class MiniExcelSpreadsheetReader : ISpreadsheetReader
{
    public IReadOnlyList<IReadOnlyDictionary<string, string?>> Read(UploadedFile file)
    {
        using var buffer = new MemoryStream();
        file.Content.CopyTo(buffer);
        buffer.Position = 0;

        var isCsv = Path.GetExtension(file.FileName).Equals(".csv", StringComparison.OrdinalIgnoreCase);
        var configuration = isCsv ? new CsvConfiguration { Seperator = DetectSeparator(buffer) } : null;
        var rows = MiniExcel.Query(buffer, useHeaderRow: true, excelType: isCsv ? ExcelType.CSV : ExcelType.XLSX, configuration: configuration);

        var result = new List<IReadOnlyDictionary<string, string?>>();
        foreach (IDictionary<string, object?> row in rows)
        {
            var values = row.ToDictionary(
                cell => NormalizeHeader(cell.Key),
                cell => Convert.ToString(cell.Value, CultureInfo.InvariantCulture),
                StringComparer.OrdinalIgnoreCase);

            if (values.Values.Any(v => !string.IsNullOrWhiteSpace(v)))
            {
                result.Add(values);
            }
        }

        return result;
    }

    private static char DetectSeparator(MemoryStream buffer)
    {
        using var reader = new StreamReader(buffer, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
        var header = reader.ReadLine() ?? string.Empty;
        buffer.Position = 0;
        return header.Count(c => c == ';') > header.Count(c => c == ',') ? ';' : ',';
    }

    private static string NormalizeHeader(string header)
    {
        var decomposed = header.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed.Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark))
        {
            builder.Append(c);
        }

        return builder.ToString().Normalize(NormalizationForm.FormC).Replace(" ", string.Empty, StringComparison.Ordinal);
    }
}
