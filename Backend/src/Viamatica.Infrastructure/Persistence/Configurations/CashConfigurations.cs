using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Viamatica.Domain.CashManagement;
using Viamatica.Domain.Customers;
using Viamatica.Domain.Identity;

namespace Viamatica.Infrastructure.Persistence.Configurations;

internal sealed class CashConfiguration : IEntityTypeConfiguration<Cash>
{
    public void Configure(EntityTypeBuilder<Cash> builder)
    {
        builder.ToTable("cash");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).HasColumnName("cashid");
        builder.Property(c => c.Description).HasColumnName("cashdescription").HasMaxLength(Cash.DescriptionMaxLength);
        builder.Property(c => c.IsActive).HasColumnName("active");
        builder.Property(c => c.RowVersion).IsRowVersion();
        builder.HasOne<User>().WithMany().HasForeignKey(c => c.CurrentUserId);

        // Un cajero no puede tener más de una caja abierta.
        builder.HasIndex(c => c.CurrentUserId).IsUnique().HasFilter("[currentuserid] IS NOT NULL");

        builder.HasMany(c => c.Assignments).WithOne().HasForeignKey(a => a.CashId).OnDelete(DeleteBehavior.ClientCascade);
    }
}

internal sealed class UserCashConfiguration : IEntityTypeConfiguration<UserCash>
{
    public void Configure(EntityTypeBuilder<UserCash> builder)
    {
        builder.ToTable("usercash");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).HasColumnName("usercashid");
        builder.Property(a => a.CashId).HasColumnName("cash_cashid");
        builder.Property(a => a.UserId).HasColumnName("user_userid");
        builder.HasOne(a => a.User).WithMany().HasForeignKey(a => a.UserId);
        builder.HasIndex(a => new { a.CashId, a.UserId }).IsUnique().HasFilter("[isdeleted] = 0");
    }
}

internal sealed class AttentionTypeConfiguration : IEntityTypeConfiguration<AttentionType>
{
    public void Configure(EntityTypeBuilder<AttentionType> builder)
    {
        builder.ToTable("attentiontype");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).HasColumnName("attentiontypeid").HasMaxLength(3).IsUnicode(false);
        builder.Property(t => t.Description).HasMaxLength(100);
        builder.HasData(
            new AttentionType(AttentionType.CustomerService, "Atención al cliente"),
            new AttentionType(AttentionType.ServicePayment, "Pago de servicio"),
            new AttentionType(AttentionType.ServiceContracting, "Contratación de servicio"));
    }
}

internal sealed class AttentionStatusConfiguration : IEntityTypeConfiguration<AttentionStatus>
{
    public void Configure(EntityTypeBuilder<AttentionStatus> builder)
    {
        builder.ToTable("attentionstatus");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).HasColumnName("statusid").ValueGeneratedNever();
        builder.Property(s => s.Description).HasMaxLength(30);
        builder.HasData(
            new AttentionStatus(AttentionStatus.InProgress, "En atención"),
            new AttentionStatus(AttentionStatus.Attended, "Atendida"),
            new AttentionStatus(AttentionStatus.Cancelled, "Cancelada"));
    }
}

internal sealed class TurnConfiguration : IEntityTypeConfiguration<Turn>
{
    public void Configure(EntityTypeBuilder<Turn> builder)
    {
        builder.ToTable("turn");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).HasColumnName("turnid");
        builder.Property(t => t.Code).HasColumnName("description").HasMaxLength(7).IsUnicode(false);
        builder.Property(t => t.IssuedAt).HasColumnName("date");
        builder.Property(t => t.CashId).HasColumnName("cash_cashid");
        builder.Property(t => t.AttentionTypeId).HasColumnName("attentiontype_attentiontypeid").HasMaxLength(3).IsUnicode(false);
        builder.Property(t => t.AssignedByUserId).HasColumnName("usergestorid");
        builder.Property(t => t.Status).HasMaxLength(3).IsUnicode(false);

        builder.HasOne(t => t.Cash).WithMany().HasForeignKey(t => t.CashId);
        builder.HasOne(t => t.AttentionType).WithMany().HasForeignKey(t => t.AttentionTypeId);
        builder.HasOne<User>().WithMany().HasForeignKey(t => t.AssignedByUserId);

        builder.HasIndex(t => new { t.TurnDate, t.Code }).IsUnique();
        builder.HasIndex(t => new { t.CashId, t.Status });
    }
}

internal sealed class AttentionConfiguration : IEntityTypeConfiguration<Attention>
{
    public void Configure(EntityTypeBuilder<Attention> builder)
    {
        builder.ToTable("attention");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).HasColumnName("attentionid");
        builder.Property(a => a.TurnId).HasColumnName("turn_turnid");
        builder.Property(a => a.ClientId).HasColumnName("client_clientid");
        builder.Property(a => a.AttentionTypeId).HasColumnName("attentiontype_attentiontypeid").HasMaxLength(3).IsUnicode(false);
        builder.Property(a => a.StatusId).HasColumnName("attentionstatus_statusid");
        builder.Property(a => a.Notes).HasMaxLength(Attention.NotesMaxLength);

        builder.HasOne(a => a.Turn).WithMany().HasForeignKey(a => a.TurnId);
        builder.HasOne<Client>().WithMany().HasForeignKey(a => a.ClientId);
        builder.HasOne<AttentionType>().WithMany().HasForeignKey(a => a.AttentionTypeId);
        builder.HasOne(a => a.Status).WithMany().HasForeignKey(a => a.StatusId);
        builder.HasOne<User>().WithMany().HasForeignKey(a => a.UserId);

        // Un cajero tiene como máximo una atención en curso.
        builder.HasIndex(a => a.UserId).IsUnique().HasFilter("[attentionstatus_statusid] = 1 AND [isdeleted] = 0");
    }
}

internal sealed class TurnSequenceConfiguration : IEntityTypeConfiguration<TurnSequence>
{
    public void Configure(EntityTypeBuilder<TurnSequence> builder)
    {
        builder.ToTable("turnsequence");
        builder.HasKey(s => new { s.AttentionTypeId, s.TurnDate });
        builder.Property(s => s.AttentionTypeId).HasMaxLength(3).IsUnicode(false);
        builder.HasOne<AttentionType>().WithMany().HasForeignKey(s => s.AttentionTypeId);
    }
}
