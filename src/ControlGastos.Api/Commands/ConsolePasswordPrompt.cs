using System.Text;

namespace ControlGastos.Api.Commands;

public sealed class ConsolePasswordPrompt : IPasswordPrompt
{
    public string ReadPassword(string prompt)
    {
        Console.Write(prompt);

        // ReadKey needs a real keyboard and throws when input comes from a pipe or a file,
        // so piped input is read as plain lines. Never trimmed: spaces are part of the password.
        if (Console.IsInputRedirected)
        {
            return Console.In.ReadLine() ?? string.Empty;
        }

        var password = new StringBuilder();
        while (true)
        {
            // intercept: true keeps the key off the screen, so the password is never shown.
            var key = Console.ReadKey(intercept: true);

            if (key.Key == ConsoleKey.Enter)
            {
                Console.WriteLine();
                return password.ToString();
            }

            if (key.Key == ConsoleKey.Backspace)
            {
                RemoveLastCharacter(password);
            }
            else if (!char.IsControl(key.KeyChar))
            {
                // Arrows and function keys arrive as control characters and are ignored.
                password.Append(key.KeyChar);
            }
        }
    }

    private static void RemoveLastCharacter(StringBuilder password)
    {
        if (password.Length == 0)
        {
            return;
        }

        // An emoji takes two chars (a surrogate pair): remove both halves together.
        var removeCount = password.Length >= 2 && char.IsSurrogatePair(password[^2], password[^1]) ? 2 : 1;
        password.Length -= removeCount;
    }
}
