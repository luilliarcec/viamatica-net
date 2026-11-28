using Viamatica.Domain.Common;

namespace Viamatica.Domain.Contracts;

/// <summary>Pago de un contrato registrado por un cajero (tabla <c>payments</c>).</summary>
public sealed class Payment : AuditableEntity<int>
{
    public const int ReferenceMaxLength = 50;

    private Payment()
    {
    }

    public int ContractId { get; private set; }
    public int ClientId { get; private set; }
    public int PaymentMethodId { get; private set; }
    public decimal Amount { get; private set; }
    public DateTimeOffset PaymentDate { get; private set; }
    public string? Reference { get; private set; }
    public int UserId { get; private set; }

    /// <summary>Registra un pago de un contrato activo. Si no se indica forma de pago, se usa la del contrato.</summary>
    public static Payment Register(Contract contract, decimal amount, int? paymentMethodId, string? reference, int cashierId, DateTimeOffset now)
    {
        contract.EnsureActive();

        if (reference is { Length: > ReferenceMaxLength })
        {
            throw DomainException.Validation("payment.reference.length", $"La referencia no puede superar {ReferenceMaxLength} caracteres.", "reference");
        }

        return new Payment
        {
            ContractId = contract.Id,
            ClientId = contract.ClientId,
            PaymentMethodId = paymentMethodId ?? contract.PaymentMethodId,
            Amount = Money.EnsurePositive(amount, "amount", "El monto"),
            PaymentDate = now,
            Reference = string.IsNullOrWhiteSpace(reference) ? null : reference.Trim(),
            UserId = cashierId,
        };
    }
}
