using Viamatica.Domain.Common;

namespace Viamatica.Domain.Contracts;

/// <summary>Reglas de montos: mayores que 0 y con máximo 2 decimales.</summary>
public static class Money
{
    public const decimal MaxAmount = 99_999_999.99m;

    public static decimal EnsurePositive(decimal amount, string field, string label)
    {
        if (amount <= 0)
        {
            throw DomainException.Validation("money.not_positive", $"{label} debe ser mayor que 0.", field);
        }

        if (decimal.Round(amount, 2) != amount)
        {
            throw DomainException.Validation("money.decimals", $"{label} admite máximo 2 decimales.", field);
        }

        return amount <= MaxAmount
            ? amount
            : throw DomainException.Validation("money.too_large", $"{label} supera el máximo permitido.", field);
    }
}
