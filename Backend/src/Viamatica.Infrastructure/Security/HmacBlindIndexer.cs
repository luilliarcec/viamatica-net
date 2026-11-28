using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace Viamatica.Infrastructure.Security;

/// <summary>Índice determinista de un valor cifrado, para buscar y garantizar unicidad sin descifrar.</summary>
public interface IBlindIndexer
{
    string Compute(string value);
}

/// <summary>HMAC-SHA256 del valor normalizado (minúsculas, sin espacios extremos), en hexadecimal.</summary>
public sealed class HmacBlindIndexer : IBlindIndexer
{
    private readonly byte[] _key;

    public HmacBlindIndexer(IOptions<EncryptionOptions> options) =>
        _key = KeyBytes.Decode(options.Value.BlindIndexKey, nameof(EncryptionOptions.BlindIndexKey), exactLength: 32);

    public string Compute(string value)
    {
        var normalized = value.Trim().ToLowerInvariant();
        return Convert.ToHexString(HMACSHA256.HashData(_key, Encoding.UTF8.GetBytes(normalized)));
    }
}
