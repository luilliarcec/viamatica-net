using Viamatica.Domain.Common;

namespace Viamatica.Domain.CashManagement;

/// <summary>Tipo de atención (tabla <c>attentiontype</c>). Su código es el prefijo del turno.</summary>
public sealed class AttentionType : Entity<string>
{
    public const string CustomerService = "AC";
    public const string ServicePayment = "PS";
    public const string ServiceContracting = "CS";

    private AttentionType()
    {
    }

    public AttentionType(string id, string description)
    {
        Id = id;
        Description = description;
    }

    public string Description { get; private set; } = null!;
}

/// <summary>Estado de una atención (tabla <c>attentionstatus</c>).</summary>
public sealed class AttentionStatus : Entity<int>
{
    public const int InProgress = 1;
    public const int Attended = 2;
    public const int Cancelled = 3;

    private AttentionStatus()
    {
    }

    public AttentionStatus(int id, string description)
    {
        Id = id;
        Description = description;
    }

    public string Description { get; private set; } = null!;
}

/// <summary>Estado de un turno.</summary>
public static class TurnStatus
{
    public const string Pending = "PEN";
    public const string InAttention = "ENA";
    public const string Attended = "ATE";
    public const string Cancelled = "CAN";

    public static string Describe(string status) => status switch
    {
        Pending => "Pendiente",
        InAttention => "En atención",
        Attended => "Atendido",
        Cancelled => "Cancelado",
        _ => status,
    };
}
