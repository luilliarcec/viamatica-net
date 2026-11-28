using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Viamatica.Domain.Contracts;
using Viamatica.Domain.Customers;
using Viamatica.Domain.Identity;

namespace Viamatica.Infrastructure.Persistence.Configurations;

internal sealed class ServiceConfiguration : IEntityTypeConfiguration<Service>
{
    public void Configure(EntityTypeBuilder<Service> builder)
    {
        builder.ToTable("service");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).HasColumnName("serviceid");
        builder.Property(s => s.Name).HasColumnName("servicename").HasMaxLength(Service.NameMaxLength);
        builder.Property(s => s.Description).HasColumnName("servicedescription").HasMaxLength(Service.DescriptionMaxLength);
        builder.Property(s => s.Price).HasPrecision(10, 2);
        builder.HasIndex(s => s.Name).IsUnique().HasFilter("[isdeleted] = 0");
        builder.HasMany(s => s.Devices).WithOne().HasForeignKey(d => d.ServiceId).OnDelete(DeleteBehavior.ClientCascade);
    }
}

internal sealed class DeviceConfiguration : IEntityTypeConfiguration<Device>
{
    public void Configure(EntityTypeBuilder<Device> builder)
    {
        builder.ToTable("device");
        builder.HasKey(d => d.Id);
        builder.Property(d => d.Id).HasColumnName("deviceid");
        builder.Property(d => d.Name).HasColumnName("devicename").HasMaxLength(Service.DeviceNameMaxLength);
        builder.Property(d => d.ServiceId).HasColumnName("service_serviceid");
    }
}

internal sealed class PaymentMethodConfiguration : IEntityTypeConfiguration<PaymentMethod>
{
    public void Configure(EntityTypeBuilder<PaymentMethod> builder)
    {
        builder.ToTable("methodpayment");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).HasColumnName("methodpaymentid");
        builder.Property(p => p.Description).HasMaxLength(PaymentMethod.DescriptionMaxLength);
    }
}

internal sealed class ContractStatusConfiguration : IEntityTypeConfiguration<ContractStatus>
{
    public void Configure(EntityTypeBuilder<ContractStatus> builder)
    {
        builder.ToTable("statuscontract");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).HasColumnName("statusid").HasMaxLength(3).IsUnicode(false);
        builder.Property(s => s.Description).HasMaxLength(50);
        builder.HasData(
            new ContractStatus(ContractStatus.Active, "Contrato vigente"),
            new ContractStatus(ContractStatus.Replaced, "Contrato sustituido"),
            new ContractStatus(ContractStatus.Renewed, "Renovación de servicio"),
            new ContractStatus(ContractStatus.Cancelled, "Contrato cancelado"));
    }
}

internal sealed class ContractConfiguration : IEntityTypeConfiguration<Contract>
{
    public void Configure(EntityTypeBuilder<Contract> builder)
    {
        builder.ToTable("contract");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).HasColumnName("contractid");
        builder.Property(c => c.ServiceId).HasColumnName("service_serviceid");
        builder.Property(c => c.StatusId).HasColumnName("statuscontract_statusid").HasMaxLength(3).IsUnicode(false);
        builder.Property(c => c.ClientId).HasColumnName("client_clientid");
        builder.Property(c => c.PaymentMethodId).HasColumnName("methodpayment_methodpaymentid");

        builder.HasOne(c => c.Service).WithMany().HasForeignKey(c => c.ServiceId);
        builder.HasOne<ContractStatus>().WithMany().HasForeignKey(c => c.StatusId);
        builder.HasOne<Client>().WithMany().HasForeignKey(c => c.ClientId);
        builder.HasOne<PaymentMethod>().WithMany().HasForeignKey(c => c.PaymentMethodId);
        builder.HasOne<Contract>().WithMany().HasForeignKey(c => c.PreviousContractId);

        builder.HasIndex(c => new { c.ClientId, c.StatusId });
    }
}

internal sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("payments");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).HasColumnName("paymentid");
        builder.Property(p => p.ClientId).HasColumnName("client_clientid");
        builder.Property(p => p.ContractId).HasColumnName("contract_contractid");
        builder.Property(p => p.PaymentMethodId).HasColumnName("methodpayment_methodpaymentid");
        builder.Property(p => p.Amount).HasPrecision(10, 2);
        builder.Property(p => p.Reference).HasMaxLength(Payment.ReferenceMaxLength);

        builder.HasOne<Client>().WithMany().HasForeignKey(p => p.ClientId);
        builder.HasOne<Contract>().WithMany().HasForeignKey(p => p.ContractId);
        builder.HasOne<PaymentMethod>().WithMany().HasForeignKey(p => p.PaymentMethodId);
        builder.HasOne<User>().WithMany().HasForeignKey(p => p.UserId);
    }
}
