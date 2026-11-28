using Viamatica.Application.Common;

namespace Viamatica.Application.Identity;

public sealed record LoginRequest(string Username, string Password);

public sealed record AuthenticatedUserDto(int Id, string Username, string FirstName, string LastName, string Email, RoleDto Role);

public sealed record LoginResponse(string AccessToken, DateTimeOffset ExpiresAt, AuthenticatedUserDto User);

public sealed record ProfileDto(
    int Id,
    string Username,
    string FirstName,
    string LastName,
    string Email,
    string Identification,
    RoleDto Role,
    StatusDto Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? LastLoginAt);

public sealed record ForgotPasswordRequest(string Email);

public sealed record ResetPasswordRequest(string Token, string NewPassword);

public sealed record UserDto(
    int Id,
    string Username,
    string FirstName,
    string LastName,
    string FullName,
    string Email,
    string Identification,
    RoleDto Role,
    StatusDto Status,
    DateTimeOffset CreatedAt,
    UserSummaryDto? CreatedBy,
    UserSummaryDto? ApprovedBy,
    DateTimeOffset? ApprovedAt,
    DateTimeOffset? LastLoginAt);

public sealed record CreateUserRequest(
    string Username,
    string Password,
    string Email,
    string Identification,
    string FirstName,
    string LastName,
    int RoleId);

public sealed record UpdateUserRequest(string Email, string Identification, string FirstName, string LastName, int RoleId);

public sealed record ChangeUserStatusRequest(string Status);

public sealed record UserFilter(int Page = 1, int PageSize = 10, string? Search = null, int? RoleId = null, string? Status = null)
    : PageRequest(Page, PageSize, Search);

public sealed record MenuItemDto(int Id, string Title, string Icon, string Route, int Order);
