using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Viamatica.Application.Tests.Fakes;
using Viamatica.Domain.Identity;
using Viamatica.Infrastructure.Security;

namespace Viamatica.Application.Tests.Infrastructure;

public sealed class SecurityTests
{
    private static readonly IOptions<EncryptionOptions> Keys = Options.Create(new EncryptionOptions
    {
        DataKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
        BlindIndexKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
    });

    private static readonly JwtOptions Jwt = new()
    {
        SigningKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
        EncryptionKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
    };

    [Fact]
    public void Cifrado_aes_gcm_es_reversible_y_no_determinista()
    {
        var encryptor = new AesGcmFieldEncryptor(Keys);

        var first = encryptor.Encrypt("ana@correo.com");
        var second = encryptor.Encrypt("ana@correo.com");

        Assert.NotEqual(first, second);
        Assert.DoesNotContain("ana", first, StringComparison.Ordinal);
        Assert.Equal("ana@correo.com", encryptor.Decrypt(first));
    }

    [Fact]
    public void Indice_ciego_es_determinista_y_normalizado()
    {
        var indexer = new HmacBlindIndexer(Keys);

        Assert.Equal(indexer.Compute("Ana@Correo.com "), indexer.Compute("ana@correo.com"));
        Assert.NotEqual(indexer.Compute("ana@correo.com"), indexer.Compute("eva@correo.com"));
        Assert.Equal(64, indexer.Compute("x").Length);
    }

    [Fact]
    public void Hash_de_contrasena_verifica_solo_la_correcta()
    {
        var hasher = new IdentityPasswordHasher();
        var hash = hasher.Hash("Cajero123");

        Assert.NotEqual("Cajero123", hash);
        Assert.True(hasher.Verify(hash, "Cajero123"));
        Assert.False(hasher.Verify(hash, "cajero123"));
    }

    [Fact]
    public async Task Token_jwe_no_es_legible_sin_la_llave_y_valida_con_ella()
    {
        var user = Builders.User(3, Builders.Cajero, "cajero01");
        var session = UserSession.Start(3, DateTimeOffset.UtcNow, TimeSpan.FromHours(1), null, null);
        var token = new JweTokenService(Options.Create(Jwt)).Create(user, session).Token;

        Assert.Equal(5, token.Split('.').Length);
        var payloadSegment = Base64UrlEncoder.Decode(token.Split('.')[0]);
        Assert.Contains("A256KW", payloadSegment, StringComparison.Ordinal);
        foreach (var segment in token.Split('.').Skip(1))
        {
            var bytes = SafeDecode(segment);
            Assert.DoesNotContain("cajero01", Encoding.UTF8.GetString(bytes), StringComparison.Ordinal);
        }

        var parameters = new TokenValidationParameters
        {
            ValidIssuer = Jwt.Issuer,
            ValidAudience = Jwt.Audience,
            IssuerSigningKey = Jwt.SigningSecurityKey,
            TokenDecryptionKey = Jwt.EncryptionSecurityKey,
        };
        var handler = new JsonWebTokenHandler();
        var valid = await handler.ValidateTokenAsync(token, parameters);
        Assert.True(valid.IsValid);
        Assert.Equal(RoleCodes.Cajero, valid.Claims[TokenClaims.Role]);
        Assert.Equal(session.Id.ToString(), valid.Claims[TokenClaims.Session]);

        parameters.TokenDecryptionKey = new SymmetricSecurityKey(RandomNumberGenerator.GetBytes(32));
        Assert.False((await handler.ValidateTokenAsync(token, parameters)).IsValid);
    }

    private static byte[] SafeDecode(string segment)
    {
        try
        {
            return Base64UrlEncoder.DecodeBytes(segment);
        }
        catch (FormatException)
        {
            return [];
        }
    }
}
