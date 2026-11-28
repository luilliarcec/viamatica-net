namespace Viamatica.Infrastructure.Logging;

/// <summary>Valores de la propiedad <c>LogCategory</c> que Serilog usa para separar los archivos de log.</summary>
public static class LogCategories
{
    public const string PropertyName = "LogCategory";
    public const string Audit = "Audit";
    public const string Security = "Security";

    public static Dictionary<string, object> Scope(string category) => new(StringComparer.Ordinal) { [PropertyName] = category };
}
