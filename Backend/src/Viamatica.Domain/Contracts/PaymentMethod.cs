using Viamatica.Domain.Common;

namespace Viamatica.Domain.Contracts;

/// <summary>Forma de pago (tabla <c>methodpayment</c>).</summary>
public sealed class PaymentMethod : AuditableEntity<int>
{
    public const int DescriptionMaxLength = 50;

    private PaymentMethod()
    {
    }

    public string Description { get; private set; } = null!;

    public static PaymentMethod Create(string description) => new() { Description = Validate(description) };

    public void Update(string description) => Description = Validate(description);

    private static string Validate(string? description)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            throw DomainException.Validation("payment_method.required", "La descripción es obligatoria.", "description");
        }

        var trimmed = description.Trim();
        return trimmed.Length <= DescriptionMaxLength
            ? trimmed
            : throw DomainException.Validation("payment_method.length", $"La descripción no puede superar {DescriptionMaxLength} caracteres.", "description");
    }
}
