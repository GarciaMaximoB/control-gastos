namespace ControlGastos.Core.Users;

public enum SetPasswordOutcome
{
    Created,
    PasswordChanged,
}

public sealed class UserAccountService
{
    private readonly IPasswordHasher _passwordHasher;
    private readonly IUserRepository _userRepository;

    public UserAccountService(IPasswordHasher passwordHasher, IUserRepository userRepository)
    {
        _passwordHasher = passwordHasher;
        _userRepository = userRepository;
    }

    /// <summary>
    /// Creates the user if it does not exist, or replaces its password if it does.
    /// </summary>
    public async Task<SetPasswordOutcome> SetPasswordAsync(
        string username, string password, CancellationToken cancellationToken)
    {
        var normalizedUsername = Username.Normalize(username);

        // Callers validate first to show a friendly message; this guard keeps invalid data
        // out of the database even if a caller forgets.
        if (!Username.IsValid(normalizedUsername))
        {
            throw new ArgumentException("The username is not valid.", nameof(username));
        }

        if (!PasswordPolicy.IsValid(password))
        {
            throw new ArgumentException("The password does not meet the password policy.", nameof(password));
        }

        var passwordHash = _passwordHasher.Hash(password);

        if (await _userRepository.ChangePasswordHashAsync(normalizedUsername, passwordHash, cancellationToken))
        {
            return SetPasswordOutcome.PasswordChanged;
        }

        await _userRepository.AddAsync(normalizedUsername, passwordHash, cancellationToken);
        return SetPasswordOutcome.Created;
    }
}
