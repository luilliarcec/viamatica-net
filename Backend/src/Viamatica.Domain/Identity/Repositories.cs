using Viamatica.Domain.Common;

namespace Viamatica.Domain.Identity;

public interface IUserRepository : IRepository<User, int>
{
    Task<User?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default);

    Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);

    /// <summary>Incluye usuarios eliminados: un nombre de usuario nunca se reutiliza.</summary>
    Task<bool> UsernameExistsAsync(string username, CancellationToken cancellationToken = default);

    Task<bool> EmailExistsAsync(string email, int? excludingUserId, CancellationToken cancellationToken = default);

    Task<bool> IdentificationExistsAsync(string identification, int? excludingUserId, CancellationToken cancellationToken = default);
}

public interface IRoleRepository
{
    Task<Role?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<Role?> GetByCodeAsync(string code, CancellationToken cancellationToken = default);
}

public interface IUserSessionRepository
{
    Task<UserSession?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<UserSession>> GetActiveByUserAsync(int userId, DateTimeOffset now, CancellationToken cancellationToken = default);

    Task<bool> HasActiveSessionAsync(int userId, DateTimeOffset now, CancellationToken cancellationToken = default);

    void Add(UserSession session);
}

public interface IPasswordResetTokenRepository
{
    Task<PasswordResetToken?> GetByHashAsync(string tokenHash, CancellationToken cancellationToken = default);

    void Add(PasswordResetToken token);
}
