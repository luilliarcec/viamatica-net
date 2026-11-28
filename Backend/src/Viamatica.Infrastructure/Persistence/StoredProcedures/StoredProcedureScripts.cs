using System.Reflection;

namespace Viamatica.Infrastructure.Persistence.StoredProcedures;

/// <summary>Lee los scripts de stored procedures incrustados (fuente: Backend/database/stored-procedures).</summary>
internal static class StoredProcedureScripts
{
    private const string Prefix = "StoredProcedures.";

    public static IReadOnlyList<string> All()
    {
        var assembly = typeof(StoredProcedureScripts).Assembly;
        return assembly.GetManifestResourceNames()
            .Where(name => name.StartsWith(Prefix, StringComparison.Ordinal))
            .Order(StringComparer.Ordinal)
            .Select(name => Read(assembly, name))
            .ToList();
    }

    private static string Read(Assembly assembly, string name)
    {
        using var stream = assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"No se encontró el script {name}.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
