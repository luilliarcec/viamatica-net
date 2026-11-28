using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace Viamatica.Infrastructure.Security;

/// <summary>Cifra y descifra campos de texto en la base de datos.</summary>
public interface IFieldEncryptor
{
    string Encrypt(string plaintext);

    string Decrypt(string ciphertext);
}

/// <summary>
/// AES-256-GCM con nonce aleatorio por valor. Formato almacenado: Base64(nonce[12] | cifrado | tag[16]).
/// Un mismo correo produce un texto cifrado distinto cada vez; para buscar se usa <see cref="IBlindIndexer"/>.
/// </summary>
public sealed class AesGcmFieldEncryptor : IFieldEncryptor
{
    private const int NonceSize = 12;
    private const int TagSize = 16;

    private readonly byte[] _key;

    public AesGcmFieldEncryptor(IOptions<EncryptionOptions> options) =>
        _key = KeyBytes.Decode(options.Value.DataKey, nameof(EncryptionOptions.DataKey), exactLength: 32);

    public string Encrypt(string plaintext)
    {
        var plain = Encoding.UTF8.GetBytes(plaintext);
        var buffer = new byte[NonceSize + plain.Length + TagSize];
        var nonce = buffer.AsSpan(0, NonceSize);
        RandomNumberGenerator.Fill(nonce);

        using var aes = new AesGcm(_key, TagSize);
        aes.Encrypt(nonce, plain, buffer.AsSpan(NonceSize, plain.Length), buffer.AsSpan(NonceSize + plain.Length, TagSize));
        return Convert.ToBase64String(buffer);
    }

    public string Decrypt(string ciphertext)
    {
        var buffer = Convert.FromBase64String(ciphertext);
        var plainLength = buffer.Length - NonceSize - TagSize;
        var plain = new byte[plainLength];

        using var aes = new AesGcm(_key, TagSize);
        aes.Decrypt(buffer.AsSpan(0, NonceSize), buffer.AsSpan(NonceSize, plainLength), buffer.AsSpan(NonceSize + plainLength, TagSize), plain);
        return Encoding.UTF8.GetString(plain);
    }
}
