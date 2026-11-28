using System.Globalization;
using System.Text.RegularExpressions;
using Viamatica.Domain.Common;

namespace Viamatica.Domain.CashManagement;

/// <summary>Código del turno: 2 letras mayúsculas del tipo de atención y 4 dígitos (por ejemplo AC0001).</summary>
public sealed partial record TurnCode
{
    public const int Length = 6;
    public const int MaxSequence = 9999;

    private TurnCode(string value) => Value = value;

    public string Value { get; }

    public static TurnCode From(string attentionTypeCode, int sequence)
    {
        if (sequence is < 1 or > MaxSequence)
        {
            throw DomainException.Conflict("turn.sequence.exhausted", $"Se alcanzó el máximo de {MaxSequence} turnos diarios para el tipo {attentionTypeCode}.");
        }

        return Parse(string.Concat(attentionTypeCode, sequence.ToString("D4", CultureInfo.InvariantCulture)));
    }

    public static TurnCode Parse(string value)
    {
        if (!Pattern().IsMatch(value))
        {
            throw DomainException.Validation("turn.code.invalid", "El código del turno debe tener 2 letras mayúsculas y 4 números.", "code");
        }

        return new TurnCode(value);
    }

    public override string ToString() => Value;

    [GeneratedRegex("^[A-Z]{2}[0-9]{4}$", RegexOptions.CultureInvariant)]
    private static partial Regex Pattern();
}
