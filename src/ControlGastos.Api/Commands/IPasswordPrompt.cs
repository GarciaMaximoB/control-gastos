namespace ControlGastos.Api.Commands;

/// <summary>
/// Asks the person at the terminal for a password. An interface so tests can answer
/// without a real keyboard.
/// </summary>
public interface IPasswordPrompt
{
    string ReadPassword(string prompt);
}
