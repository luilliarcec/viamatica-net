using Viamatica.Application.Common;
using Viamatica.Application.Identity;

namespace Viamatica.Application.Reporting;

public sealed record WelcomeUserDto(int Id, string Username, string FirstName, string LastName, string Email, RoleDto Role, DateTimeOffset? LastLoginAt);

public sealed record WelcomeDto(WelcomeUserDto User, int AttendedTurnsToday, IReadOnlyList<UserDto> PendingApprovalUsers);

public sealed record DashboardRequest(DateOnly? From, DateOnly? To);

public sealed record UserIndicatorsDto(int Total, int Active, int Inactive, int Blocked, int Pending, int WithActiveSession, int WithoutActiveSession);

public sealed record CashIndicatorDto(int CashId, string Description, bool IsActive, bool IsOpen, int TurnsCreated, int TurnsAttended, int TurnsCancelled);

public sealed record CashierIndicatorDto(int UserId, string Username, string FullName, int Attentions, int Attended, int Cancelled);

public sealed record GestorIndicatorDto(int UserId, string Username, string FullName, int TurnsAssigned, int TurnsAttended);

public sealed record DashboardDto(
    DateOnly From,
    DateOnly To,
    UserIndicatorsDto Users,
    IReadOnlyList<CashIndicatorDto> Cashes,
    IReadOnlyList<CashierIndicatorDto> Cashiers,
    IReadOnlyList<GestorIndicatorDto> Gestors);

/// <summary>Consultas de reportes resueltas con stored procedures.</summary>
public interface IReportQueries
{
    Task<int> GetAttendedTurnsAsync(int userId, string roleCode, DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken = default);

    Task<DashboardDto> GetDashboardAsync(DateOnly from, DateOnly to, DateTimeOffset start, DateTimeOffset end, DateTimeOffset now, CancellationToken cancellationToken = default);
}
