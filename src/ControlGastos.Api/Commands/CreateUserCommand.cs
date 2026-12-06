using ControlGastos.Core.Users;

namespace ControlGastos.Api.Commands;

/// <summary>
/// The <c>create-user</c> console command: creates a user, or changes its password if it exists.
/// There is no sign-up page, so this is the only way to get an account.
/// </summary>
public sealed class CreateUserCommand
{
    private readonly UserAccountService _userAccountService;
    private readonly IPasswordPrompt _passwordPrompt;
    private readonly TextWriter _output;

    public CreateUserCommand(UserAccountService userAccountService, IPasswordPrompt passwordPrompt, TextWriter output)
    {
        _userAccountService = userAccountService;
        _passwordPrompt = passwordPrompt;
        _output = output;
    }

    /// <returns>The process exit code: 0 on success, 1 if the input was rejected.</returns>
    public async Task<int> RunAsync(string username, CancellationToken cancellationToken)
    {
        var normalizedUsername = Username.Normalize(username);

        // Checked before asking for the password, so a typo does not cost two password entries.
        if (!Username.IsValid(normalizedUsername))
        {
            _output.WriteLine(
                $"El nombre de usuario debe tener entre 1 y {Username.MaxLength} caracteres y solo puede usar " +
                "letras sin acentos (a-z), números (0-9), punto (.), guion bajo (_) y guion (-).");
            return 1;
        }

        var password = _passwordPrompt.ReadPassword("Contraseña: ");
        if (!PasswordPolicy.IsValid(password))
        {
            _output.WriteLine(
                $"La contraseña debe tener entre {PasswordPolicy.MinLength} y {PasswordPolicy.MaxLength} caracteres.");
            return 1;
        }

        // The password is typed without seeing it, so a second entry catches typos.
        var confirmation = _passwordPrompt.ReadPassword("Repetir la contraseña: ");
        if (password != confirmation)
        {
            _output.WriteLine("Las contraseñas no coinciden.");
            return 1;
        }

        var outcome = await _userAccountService.SetPasswordAsync(normalizedUsername, password, cancellationToken);

        // Distinct messages: if a typo in the name creates a second user while resetting
        // a password, the person sees "creado" and notices.
        _output.WriteLine(outcome == SetPasswordOutcome.Created
            ? $"Usuario \"{normalizedUsername}\" creado."
            : $"Contraseña de \"{normalizedUsername}\" cambiada.");
        return 0;
    }
}
