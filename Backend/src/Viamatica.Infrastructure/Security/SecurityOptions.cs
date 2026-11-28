using Microsoft.IdentityModel.Tokens;

namespace Viamatica.Infrastructure.Security;

/// <summary>Llaves para cifrar datos sensibles en la base (Base64, 32 bytes cada una).</summary>
public sealed class EncryptionOptions
{
    public const string SectionName = "Encryption";

    /// <summary>Llave AES-256 para cifrar correo e identificación de los usuarios.</summary>
    public string DataKey { get; set; } = string.Empty;

    /// <summary>Llave HMAC-SHA256 para los índices de búsqueda (blind index).</summary>
    public string BlindIndexKey { get; set; } = string.Empty;
}

/// <summary>Configuración del JWT cifrado (JWE).</summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "viamatica-cash-api";
    public string Audience { get; set; } = "viamatica-cash-portal";

    /// <summary>Llave HMAC-SHA256 de firma (Base64, mínimo 32 bytes).</summary>
    public string SigningKey { get; set; } = string.Empty;

    /// <summary>Llave AES-256 de cifrado del token (Base64, 32 bytes).</summary>
    public string EncryptionKey { get; set; } = string.Empty;

    public int LifetimeMinutes { get; set; } = 480;

    public SymmetricSecurityKey SigningSecurityKey => new(KeyBytes.Decode(SigningKey, nameof(SigningKey), minLength: 32));

    public SymmetricSecurityKey EncryptionSecurityKey => new(KeyBytes.Decode(EncryptionKey, nameof(EncryptionKey), exactLength: 32));
}

internal static class KeyBytes
{
    public static byte[] Decode(string base64, string name, int minLength = 0, int exactLength = 0)
    {
        byte[] bytes;
        try
        {
            bytes = Convert.FromBase64String(base64);
        }
        catch (FormatException ex)
        {
            throw new InvalidOperationException($"La llave {name} no es Base64 válido.", ex);
        }

        if ((exactLength > 0 && bytes.Length != exactLength) || bytes.Length < minLength)
        {
            throw new InvalidOperationException($"La llave {name} debe tener {(exactLength > 0 ? exactLength : minLength)} bytes.");
        }

        return bytes;
    }
}
