using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Viamatica.Domain.Customers;

namespace Viamatica.Infrastructure.Persistence.Configurations;

internal sealed class ClientConfiguration : IEntityTypeConfiguration<Client>
{
    public void Configure(EntityTypeBuilder<Client> builder)
    {
        builder.ToTable("client");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).HasColumnName("clientid");
        builder.Property(c => c.FirstName).HasColumnName("name").HasMaxLength(50);
        builder.Property(c => c.LastName).HasMaxLength(50);
        builder.Property(c => c.Identification).HasMaxLength(13).IsUnicode(false);
        builder.Property(c => c.Email).HasMaxLength(120);
        builder.Property(c => c.PhoneNumber).HasMaxLength(13).IsUnicode(false);
        builder.Property(c => c.Address).HasMaxLength(100);
        builder.Property(c => c.ReferenceAddress).HasMaxLength(100);
        builder.Property(c => c.Status).HasMaxLength(3).IsUnicode(false);

        // Sin filtro: una identificación nunca se reutiliza, aunque el cliente se elimine.
        builder.HasIndex(c => c.Identification).IsUnique();
    }
}
