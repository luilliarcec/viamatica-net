using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Options;
using Viamatica.Infrastructure.Security;

namespace Viamatica.Infrastructure.Persistence;

/// <summary>Solo para <c>dotnet ef migrations</c>: las llaves son aleatorias porque las migraciones no cifran datos.</summary>
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var keys = Options.Create(new EncryptionOptions
        {
            DataKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
            BlindIndexKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
        });

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(Environment.GetEnvironmentVariable("ConnectionStrings__Default") ?? "Server=localhost;Database=ViamaticaCash;Trusted_Connection=False;TrustServerCertificate=True")
            .Options;

        return new AppDbContext(options, new AesGcmFieldEncryptor(keys), new HmacBlindIndexer(keys));
    }
}
