namespace Viamatica.Application.Common;

public sealed record StatusDto(string Code, string Description);

public sealed record RoleDto(int Id, string Code, string Name);

public sealed record UserSummaryDto(int Id, string Username, string FullName);

public sealed record ClientRefDto(int Id, string FullName, string Identification);

public sealed record BulkRowError(int Row, string Message);

public sealed record BulkUploadResult(int TotalRows, int Created, int Failed, IReadOnlyList<BulkRowError> Errors);

/// <summary>Archivo subido para carga masiva.</summary>
public sealed record UploadedFile(string FileName, long Length, Stream Content);
