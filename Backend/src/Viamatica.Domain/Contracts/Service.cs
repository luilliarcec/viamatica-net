using Viamatica.Domain.Common;

namespace Viamatica.Domain.Contracts;

/// <summary>Servicio de internet que se puede contratar (tabla <c>service</c>).</summary>
public sealed class Service : AuditableEntity<int>
{
    public const int NameMaxLength = 100;
    public const int DescriptionMaxLength = 150;
    public const int DeviceNameMaxLength = 50;

    private readonly List<Device> _devices = [];

    private Service()
    {
    }

    public string Name { get; private set; } = null!;
    public string Description { get; private set; } = null!;
    public int SpeedMbps { get; private set; }
    public decimal Price { get; private set; }
    public IReadOnlyCollection<Device> Devices => _devices;

    public static Service Create(string name, string description, int speedMbps, decimal price, IEnumerable<string> devices)
    {
        var service = new Service();
        service.Update(name, description, speedMbps, price, devices);
        return service;
    }

    public void Update(string name, string description, int speedMbps, decimal price, IEnumerable<string> devices)
    {
        Name = Text(name, NameMaxLength, "name", "El nombre del servicio");
        Description = Text(description, DescriptionMaxLength, "description", "La descripción del servicio");

        if (speedMbps <= 0)
        {
            throw DomainException.Validation("service.speed.invalid", "La velocidad debe ser mayor que 0 Mbps.", "speedMbps");
        }

        SpeedMbps = speedMbps;
        Price = Money.EnsurePositive(price, "price", "El precio");
        ReplaceDevices(devices);
    }

    private void ReplaceDevices(IEnumerable<string> devices)
    {
        var names = devices
            .Select(d => Text(d, DeviceNameMaxLength, "devices", "El nombre del equipo"))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        _devices.RemoveAll(d => !names.Contains(d.Name, StringComparer.OrdinalIgnoreCase));
        foreach (var name in names.Where(n => !_devices.Exists(d => d.Name.Equals(n, StringComparison.OrdinalIgnoreCase))))
        {
            _devices.Add(new Device(name));
        }
    }

    private static string Text(string? value, int maxLength, string field, string label)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw DomainException.Validation("service.field.required", $"{label} es obligatorio.", field);
        }

        var trimmed = value.Trim();
        return trimmed.Length <= maxLength
            ? trimmed
            : throw DomainException.Validation("service.field.length", $"{label} no puede superar {maxLength} caracteres.", field);
    }
}

/// <summary>Equipo incluido en un servicio (tabla <c>device</c>).</summary>
public sealed class Device : AuditableEntity<int>
{
    private Device()
    {
    }

    internal Device(string name) => Name = name;

    public string Name { get; private set; } = null!;
    public int ServiceId { get; private set; }
}
