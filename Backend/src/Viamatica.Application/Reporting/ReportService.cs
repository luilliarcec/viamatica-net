using Viamatica.Application.Abstractions;
using Viamatica.Application.Common;
using Viamatica.Application.Identity;

namespace Viamatica.Application.Reporting;

/// <summary>Resumen de bienvenida por rol e indicadores del dashboard del administrador.</summary>
public sealed class ReportService(
    IReportQueries reports,
    IUserQueries userQueries,
    ICurrentUser currentUser,
    IClock clock)
{
    public const int MaxRangeDays = 366;

    public async Task<Result<WelcomeDto>> GetWelcomeAsync(CancellationToken cancellationToken = default)
    {
        var profile = await userQueries.GetProfileAsync(currentUser.Id, cancellationToken);
        if (profile is null)
        {
            return Error.NotFound("user");
        }

        var (start, end) = clock.DayRange(clock.Today, clock.Today);
        var attended = await reports.GetAttendedTurnsAsync(currentUser.Id, currentUser.RoleCode, start, end, cancellationToken);
        var pending = currentUser.Actor.IsGestor
            ? await userQueries.GetPendingApprovalAsync(currentUser.Id, cancellationToken)
            : [];

        return new WelcomeDto(
            new WelcomeUserDto(profile.Id, profile.Username, profile.FirstName, profile.LastName, profile.Email, profile.Role, profile.LastLoginAt),
            attended,
            pending);
    }

    public async Task<Result<DashboardDto>> GetDashboardAsync(DashboardRequest request, CancellationToken cancellationToken = default)
    {
        var from = request.From ?? clock.Today;
        var to = request.To ?? clock.Today;
        if (from > to)
        {
            return Error.Validation("dashboard.range.invalid", "La fecha inicial no puede ser posterior a la final.");
        }

        if (to.DayNumber - from.DayNumber > MaxRangeDays)
        {
            return Error.Validation("dashboard.range.too_long", $"El rango no puede superar {MaxRangeDays} días.");
        }

        var (start, end) = clock.DayRange(from, to);
        return await reports.GetDashboardAsync(from, to, start, end, clock.Now, cancellationToken);
    }
}
