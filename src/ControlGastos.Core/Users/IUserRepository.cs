namespace ControlGastos.Core.Users;

/// <summary>
/// What login needs from a stored user: who it is and the hash to check the password against.
/// </summary>
public sealed record UserCredentials(Guid Id, string Username, string PasswordHash);

/// <summary>
/// Saves and finds users. Core only knows this contract; Infrastructure provides the implementation
/// that talks to Postgres. Usernames arrive already normalized.
/// </summary>
public interface IUserRepository
{
    /// <returns><c>true</c> if a user with that username existed and was updated.</returns>
    Task<bool> ChangePasswordHashAsync(string username, string passwordHash, CancellationToken cancellationToken);

    Task AddAsync(string username, string passwordHash, CancellationToken cancellationToken);

    /// <returns>The user, or <c>null</c> if no user has that username.</returns>
    Task<UserCredentials?> FindByUsernameAsync(string username, CancellationToken cancellationToken);
}
