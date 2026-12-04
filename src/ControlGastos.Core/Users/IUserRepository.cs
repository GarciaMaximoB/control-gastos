namespace ControlGastos.Core.Users;

/// <summary>
/// Saves users. Core only knows this contract; Infrastructure provides the implementation
/// that talks to Postgres. Usernames arrive already normalized.
/// </summary>
public interface IUserRepository
{
    /// <returns><c>true</c> if a user with that username existed and was updated.</returns>
    Task<bool> ChangePasswordHashAsync(string username, string passwordHash, CancellationToken cancellationToken);

    Task AddAsync(string username, string passwordHash, CancellationToken cancellationToken);
}
