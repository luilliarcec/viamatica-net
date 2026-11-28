using System.Data;
using Dapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Viamatica.Application.Reporting;
using Viamatica.Domain.CashManagement;

namespace Viamatica.Infrastructure.Persistence.StoredProcedures;

/// <summary>Nombres de los stored procedures (scripts en Backend/database/stored-procedures).</summary>
internal static class StoredProcedureNames
{
    public const string TurnGenerateCode = "dbo.usp_turn_generate_code";
    public const string WelcomeAttendedTurns = "dbo.usp_welcome_attended_turns";
    public const string DashboardIndicators = "dbo.usp_dashboard_indicators";
}

/// <summary>Genera el código del turno con <c>usp_turn_generate_code</c> (secuencia diaria por tipo, sin duplicados).</summary>
internal sealed class SqlTurnCodeGenerator(AppDbContext db) : ITurnCodeGenerator
{
    public async Task<TurnCode> NextAsync(string attentionTypeCode, DateOnly turnDate, CancellationToken cancellationToken = default)
    {
        var parameters = new DynamicParameters();
        parameters.Add("AttentionTypeId", attentionTypeCode, DbType.AnsiString, size: 3);
        parameters.Add("TurnDate", turnDate.ToDateTime(TimeOnly.MinValue), DbType.Date);
        parameters.Add("Sequence", dbType: DbType.Int32, direction: ParameterDirection.Output);
        parameters.Add("Code", dbType: DbType.AnsiString, size: 6, direction: ParameterDirection.Output);

        await db.Database.GetDbConnection().ExecuteAsync(new CommandDefinition(
            StoredProcedureNames.TurnGenerateCode,
            parameters,
            transaction: db.Database.CurrentTransaction?.GetDbTransaction(),
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        // TurnCode valida el formato y el máximo diario (9999).
        return TurnCode.From(attentionTypeCode, parameters.Get<int>("Sequence"));
    }
}

/// <summary>Reportes de bienvenida y dashboard resueltos con stored procedures (Dapper).</summary>
internal sealed class ReportQueries(AppDbContext db) : IReportQueries
{
    public Task<int> GetAttendedTurnsAsync(int userId, string roleCode, DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken = default) =>
        db.Database.GetDbConnection().ExecuteScalarAsync<int>(new CommandDefinition(
            StoredProcedureNames.WelcomeAttendedTurns,
            new { UserId = userId, RoleCode = roleCode, From = from, To = to },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

    public async Task<DashboardDto> GetDashboardAsync(DateOnly from, DateOnly to, DateTimeOffset start, DateTimeOffset end, DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        using var results = await db.Database.GetDbConnection().QueryMultipleAsync(new CommandDefinition(
            StoredProcedureNames.DashboardIndicators,
            new { From = start, To = end, Now = now },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        var users = await results.ReadSingleAsync<UserIndicatorsDto>();
        var cashes = (await results.ReadAsync<CashIndicatorDto>()).ToList();
        var cashiers = (await results.ReadAsync<CashierIndicatorDto>()).ToList();
        var gestors = (await results.ReadAsync<GestorIndicatorDto>()).ToList();

        return new DashboardDto(from, to, users, cashes, cashiers, gestors);
    }
}
