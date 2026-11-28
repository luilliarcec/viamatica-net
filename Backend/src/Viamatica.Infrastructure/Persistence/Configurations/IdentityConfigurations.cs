using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Viamatica.Domain.Identity;

namespace Viamatica.Infrastructure.Persistence.Configurations;

internal sealed class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.ToTable("rol");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).HasColumnName("rolid").ValueGeneratedNever();
        builder.Property(r => r.Name).HasColumnName("rolname").HasMaxLength(50);
        builder.Property(r => r.Code).HasMaxLength(10).IsUnicode(false);
        builder.HasIndex(r => r.Code).IsUnique();
        builder.HasData(
            new Role(1, RoleCodes.Admin, "Administrador"),
            new Role(2, RoleCodes.Gestor, "Gestor"),
            new Role(3, RoleCodes.Cajero, "Cajero"));
    }
}

internal sealed class UserStatusConfiguration : IEntityTypeConfiguration<UserStatus>
{
    public void Configure(EntityTypeBuilder<UserStatus> builder)
    {
        builder.ToTable("userstatus");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).HasColumnName("statusid").HasMaxLength(3).IsUnicode(false);
        builder.Property(s => s.Description).HasMaxLength(50);
        builder.HasData(
            new UserStatus(UserStatus.Active, "Activo"),
            new UserStatus(UserStatus.Inactive, "Inactivo"),
            new UserStatus(UserStatus.Blocked, "Bloqueado"),
            new UserStatus(UserStatus.PendingApproval, "Pendiente de aprobación"));
    }
}

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public const string EmailHash = "EmailHash";
    public const string IdentificationHash = "IdentificationHash";

    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("user");
        builder.HasKey(u => u.Id);
        builder.Property(u => u.Id).HasColumnName("userid");
        builder.Property(u => u.Username).HasMaxLength(20);
        builder.HasIndex(u => u.Username).IsUnique();

        // Cifrados con AES-GCM (ver AppDbContext); se buscan por su HMAC.
        builder.Property(u => u.Email).HasMaxLength(256);
        builder.Property(u => u.Identification).HasMaxLength(128);
        builder.Property<string>(EmailHash).HasColumnName("emailhash").HasMaxLength(64).IsUnicode(false);
        builder.Property<string>(IdentificationHash).HasColumnName("identificationhash").HasMaxLength(64).IsUnicode(false);
        builder.HasIndex(EmailHash).IsUnique().HasFilter("[isdeleted] = 0");
        builder.HasIndex(IdentificationHash).IsUnique().HasFilter("[isdeleted] = 0");

        builder.Property(u => u.FirstName).HasMaxLength(50);
        builder.Property(u => u.LastName).HasMaxLength(50);
        builder.Property(u => u.PasswordHash).HasColumnName("password").HasMaxLength(256);
        builder.Property(u => u.RoleId).HasColumnName("rol_rolid");
        builder.Property(u => u.StatusId).HasColumnName("userstatus_statusid").HasMaxLength(3).IsUnicode(false);
        builder.Property(u => u.CreatedAt).HasColumnName("creationdate");
        builder.Property(u => u.CreatedBy).HasColumnName("usercreate");
        builder.Property(u => u.ApprovedBy).HasColumnName("userapproval");
        builder.Property(u => u.ApprovedAt).HasColumnName("dateapproval");

        builder.HasOne(u => u.Role).WithMany().HasForeignKey(u => u.RoleId);
        builder.HasOne(u => u.Status).WithMany().HasForeignKey(u => u.StatusId);
    }
}

internal sealed class UserSessionConfiguration : IEntityTypeConfiguration<UserSession>
{
    public void Configure(EntityTypeBuilder<UserSession> builder)
    {
        builder.ToTable("usersession");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).HasColumnName("sessionid").ValueGeneratedNever();
        builder.Property(s => s.UserId).HasColumnName("user_userid");
        builder.Property(s => s.EndReason).HasMaxLength(20).IsUnicode(false);
        builder.Property(s => s.IpAddress).HasMaxLength(64);
        builder.Property(s => s.UserAgent).HasMaxLength(256);
        builder.HasOne<User>().WithMany().HasForeignKey(s => s.UserId);
        builder.HasIndex(s => new { s.UserId, s.EndedAt });
    }
}

internal sealed class PasswordResetTokenConfiguration : IEntityTypeConfiguration<PasswordResetToken>
{
    public void Configure(EntityTypeBuilder<PasswordResetToken> builder)
    {
        builder.ToTable("passwordresettoken");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).HasColumnName("tokenid");
        builder.Property(t => t.UserId).HasColumnName("user_userid");
        builder.Property(t => t.TokenHash).HasMaxLength(64).IsUnicode(false);
        builder.HasIndex(t => t.TokenHash).IsUnique();
        builder.HasOne<User>().WithMany().HasForeignKey(t => t.UserId);
    }
}

internal sealed class MenuItemConfiguration : IEntityTypeConfiguration<MenuItem>
{
    public void Configure(EntityTypeBuilder<MenuItem> builder)
    {
        builder.ToTable("menu");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).HasColumnName("menuid").ValueGeneratedNever();
        builder.Property(m => m.Title).HasMaxLength(50);
        builder.Property(m => m.Icon).HasMaxLength(50);
        builder.Property(m => m.Route).HasMaxLength(100);
        builder.HasMany(m => m.Roles).WithOne().HasForeignKey(rm => rm.MenuItemId);
        builder.HasData(
            new MenuItem(1, "Inicio", "home", "/welcome", 1),
            new MenuItem(2, "Dashboard", "monitoring", "/dashboard", 2),
            new MenuItem(3, "Usuarios", "group", "/users", 3),
            new MenuItem(4, "Cajas", "point_of_sale", "/cashes", 4),
            new MenuItem(5, "Turnos", "confirmation_number", "/turns", 5),
            new MenuItem(6, "Procesos de caja", "payments", "/cashier", 6),
            new MenuItem(7, "Clientes", "contacts", "/clients", 7));
    }
}

internal sealed class RoleMenuConfiguration : IEntityTypeConfiguration<RoleMenu>
{
    public void Configure(EntityTypeBuilder<RoleMenu> builder)
    {
        builder.ToTable("rolmenu");
        builder.HasKey(rm => new { rm.RoleId, rm.MenuItemId });
        builder.Property(rm => rm.RoleId).HasColumnName("rol_rolid");
        builder.Property(rm => rm.MenuItemId).HasColumnName("menu_menuid");
        builder.HasOne<Role>().WithMany().HasForeignKey(rm => rm.RoleId);

        const int admin = 1, gestor = 2, cajero = 3;
        builder.HasData(
            new RoleMenu(admin, 1), new RoleMenu(gestor, 1), new RoleMenu(cajero, 1),
            new RoleMenu(admin, 2),
            new RoleMenu(admin, 3), new RoleMenu(gestor, 3),
            new RoleMenu(admin, 4), new RoleMenu(gestor, 4),
            new RoleMenu(gestor, 5),
            new RoleMenu(cajero, 6),
            new RoleMenu(cajero, 7));
    }
}
