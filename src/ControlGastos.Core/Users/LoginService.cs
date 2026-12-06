namespace ControlGastos.Core.Users;

public sealed record AuthenticatedUser(Guid Id, string Username);

/// <summary>
/// Checks a username and password. A failed login gives the same answer whether the
/// username or the password was wrong.
/// </summary>
public sealed class LoginService
{
    private readonly IPasswordHasher _passwordHasher;
    private readonly IUserRepository _userRepository;

    public LoginService(IPasswordHasher passwordHasher, IUserRepository userRepository)
    {
        _passwordHasher = passwordHasher;
        _userRepository = userRepository;
    }

    /// <returns>The user, or <c>null</c> if the username or the password is wrong.</returns>
    public async Task<AuthenticatedUser?> AuthenticateAsync(
        string username, string password, CancellationToken cancellationToken)
    {
        var normalizedUsername = Username.Normalize(username);

        // No user can have an invalid name, so there is nothing to look up.
        if (!Username.IsValid(normalizedUsername))
        {
            return null;
        }

        var credentials = await _userRepository.FindByUsernameAsync(normalizedUsername, cancellationToken);
        if (credentials is null)
        {
            return null;
        }

        var check = _passwordHasher.Verify(credentials.PasswordHash, password);
        if (check == PasswordCheck.Failed)
        {
            return null;
        }

        // Login is the only moment the plain password is known, so it is the only chance
        // to replace a hash made with weaker settings.
        if (check == PasswordCheck.ValidButOutdated)
        {
            await _userRepository.ChangePasswordHashAsync(
                credentials.Username, _passwordHasher.Hash(password), cancellationToken);
        }

        return new AuthenticatedUser(credentials.Id, credentials.Username);
    }
}
