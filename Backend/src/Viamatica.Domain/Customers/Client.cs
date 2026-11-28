using Viamatica.Domain.Common;
using Viamatica.Domain.Common.ValueObjects;

namespace Viamatica.Domain.Customers;

public static class ClientStatus
{
    public const string Active = "ACT";
    public const string Inactive = "INA";

    public static string Describe(string status) => status == Active ? "Activo" : "Inactivo";
}

/// <summary>Cliente de la empresa (tabla <c>client</c>). Se registra una sola vez por identificación.</summary>
public sealed class Client : AuditableEntity<int>
{
    private Client()
    {
    }

    public string FirstName { get; private set; } = null!;
    public string LastName { get; private set; } = null!;
    public string Identification { get; private set; } = null!;
    public string Email { get; private set; } = null!;
    public string PhoneNumber { get; private set; } = null!;
    public string Address { get; private set; } = null!;
    public string ReferenceAddress { get; private set; } = null!;
    public string Status { get; private set; } = ClientStatus.Active;

    public string FullName => $"{FirstName} {LastName}";
    public bool IsActive => Status == ClientStatus.Active;

    public static Client Register(
        PersonName firstName,
        PersonName lastName,
        Identification identification,
        EmailAddress email,
        PhoneNumber phoneNumber,
        AddressLine address,
        AddressLine referenceAddress) => new()
        {
            FirstName = firstName.Value,
            LastName = lastName.Value,
            Identification = identification.Value,
            Email = email.Value,
            PhoneNumber = phoneNumber.Value,
            Address = address.Value,
            ReferenceAddress = referenceAddress.Value,
            Status = ClientStatus.Active,
        };

    /// <summary>Actualiza los datos de contacto. La identificación no cambia.</summary>
    public void Update(
        PersonName firstName,
        PersonName lastName,
        EmailAddress email,
        PhoneNumber phoneNumber,
        AddressLine address,
        AddressLine referenceAddress)
    {
        FirstName = firstName.Value;
        LastName = lastName.Value;
        Email = email.Value;
        PhoneNumber = phoneNumber.Value;
        Address = address.Value;
        ReferenceAddress = referenceAddress.Value;
    }

    public void ChangeStatus(string status)
    {
        if (status is not (ClientStatus.Active or ClientStatus.Inactive))
        {
            throw DomainException.Validation("client.status.invalid", "El estado debe ser ACT o INA.", "status");
        }

        Status = status;
    }

    public void EnsureActive()
    {
        if (!IsActive)
        {
            throw DomainException.Conflict("client.inactive", "El cliente está inactivo.");
        }
    }
}
