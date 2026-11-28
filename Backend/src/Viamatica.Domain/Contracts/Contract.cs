using Viamatica.Domain.Common;
using Viamatica.Domain.Customers;

namespace Viamatica.Domain.Contracts;

/// <summary>Contrato de un servicio de internet (tabla <c>contract</c>). Raíz de agregado.</summary>
public sealed class Contract : AuditableEntity<int>
{
    public const int DefaultDurationMonths = 12;

    private Contract()
    {
    }

    public int ClientId { get; private set; }
    public int ServiceId { get; private set; }
    public Service Service { get; private set; } = null!;
    public int PaymentMethodId { get; private set; }
    public string StatusId { get; private set; } = null!;
    public DateTimeOffset StartDate { get; private set; }
    public DateTimeOffset EndDate { get; private set; }
    public int? PreviousContractId { get; private set; }

    public bool IsActive => ContractStatus.IsActive(StatusId);

    /// <summary>Contrata un servicio para un cliente activo, vigente por 12 meses.</summary>
    public static Contract Create(Client client, Service service, PaymentMethod paymentMethod, DateTimeOffset now)
    {
        client.EnsureActive();

        return new Contract
        {
            ClientId = client.Id,
            ServiceId = service.Id,
            Service = service,
            PaymentMethodId = paymentMethod.Id,
            StatusId = ContractStatus.Active,
            StartDate = now,
            EndDate = now.AddMonths(DefaultDurationMonths),
        };
    }

    /// <summary>
    /// Cambio de servicio (mayor o menor velocidad): este contrato queda sustituido y se devuelve
    /// uno nuevo en estado de renovación, con el nuevo servicio y la misma fecha de fin.
    /// </summary>
    public Contract ChangeService(Service newService, DateTimeOffset now)
    {
        EnsureActive();
        if (newService.Id == ServiceId)
        {
            throw DomainException.Validation("contract.same_service", "El nuevo servicio debe ser distinto del contratado.", "serviceId");
        }

        StatusId = ContractStatus.Replaced;

        return new Contract
        {
            ClientId = ClientId,
            ServiceId = newService.Id,
            Service = newService,
            PaymentMethodId = PaymentMethodId,
            StatusId = ContractStatus.Renewed,
            StartDate = now,
            EndDate = EndDate,
            PreviousContractId = Id,
        };
    }

    public void ChangePaymentMethod(PaymentMethod paymentMethod)
    {
        EnsureActive();
        if (paymentMethod.Id == PaymentMethodId)
        {
            throw DomainException.Validation("contract.same_payment_method", "El contrato ya tiene esa forma de pago.", "paymentMethodId");
        }

        PaymentMethodId = paymentMethod.Id;
    }

    /// <summary>Cancelación: cambia el estado y la fecha de fin a la fecha de cancelación.</summary>
    public void Cancel(DateTimeOffset now)
    {
        EnsureActive();
        StatusId = ContractStatus.Cancelled;
        EndDate = now;
    }

    public void EnsureActive()
    {
        if (!IsActive)
        {
            throw DomainException.Conflict("contract.not_active", "El contrato no está vigente: está sustituido o cancelado.");
        }
    }
}
