using Microsoft.AspNetCore.Identity;
using Viamatica.Application.Abstractions;

namespace Viamatica.Infrastructure.Security;

/// <summary>Hash de contraseñas de ASP.NET Core Identity (PBKDF2-HMAC-SHA512, 100 000 iteraciones, sal aleatoria).</summary>
public sealed class IdentityPasswordHasher : IPasswordHasher
{
    private static readonly object Subject = new();
    private readonly PasswordHasher<object> _hasher = new();

    public string Hash(string password) => _hasher.HashPassword(Subject, password);

    public bool Verify(string hash, string password) =>
        _hasher.VerifyHashedPassword(Subject, hash, password) is PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded;
}
