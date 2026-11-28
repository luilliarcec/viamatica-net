using Viamatica.Domain.Common;

namespace Viamatica.Domain.Contracts;

/// <summary>Estado de un contrato (tabla <c>statuscontract</c>).</summary>
public sealed class ContractStatus : Entity<string>
{
    public const string Active = "VIG";
    public const string Replaced = "SUS";
    public const string Renewed = "REN";
    public const string Cancelled = "CAN";

    private ContractStatus()
    {
    }

    public ContractStatus(string id, string description)
    {
        Id = id;
        Description = description;
    }

    public string Description { get; private set; } = null!;

    /// <summary>Un contrato vigente o renovado por cambio de servicio sigue activo.</summary>
    public static bool IsActive(string statusId) => statusId is Active or Renewed;
}
