using Microsoft.Extensions.Options;
using Viamatica.Application.Abstractions;

namespace Viamatica.Infrastructure.Time;

public sealed class ClockOptions
{
    public const string SectionName = "Clock";

    /// <summary>Zona horaria del negocio (IANA). Por defecto, Ecuador continental.</summary>
    public string TimeZone { get; set; } = "America/Guayaquil";
}

/// <summary>Hora del negocio: define qué es "hoy" para los turnos y los indicadores.</summary>
public sealed class BusinessClock(TimeProvider timeProvider, IOptions<ClockOptions> options) : IClock
{
    private readonly TimeZoneInfo _zone = Resolve(options.Value.TimeZone);

    public DateTimeOffset Now => TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), _zone);

    public DateOnly Today => DateOnly.FromDateTime(Now.DateTime);

    public (DateTimeOffset Start, DateTimeOffset End) DayRange(DateOnly from, DateOnly to) =>
        (StartOf(from), StartOf(to.AddDays(1)));

    private DateTimeOffset StartOf(DateOnly day)
    {
        var local = day.ToDateTime(TimeOnly.MinValue);
        return new DateTimeOffset(local, _zone.GetUtcOffset(local));
    }

    /// <summary>Si la imagen no trae la base de zonas horarias, se usa UTC-05:00 (Ecuador no tiene horario de verano).</summary>
    private static TimeZoneInfo Resolve(string id)
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(id);
        }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            return TimeZoneInfo.CreateCustomTimeZone(id, TimeSpan.FromHours(-5), id, id);
        }
    }
}
