namespace ControlGastos.Core.Users;

/// <summary>
/// What makes a password acceptable. Follows NIST SP 800-63B-4 and the OWASP Authentication
/// Cheat Sheet for passwords used as the only factor: a long minimum length and nothing else.
/// </summary>
public static class PasswordPolicy
{
    public const int MinLength = 15;

    // Long enough for passphrases. Passwords over the limit are rejected, never truncated.
    public const int MaxLength = 128;

    // No composition rules (uppercase, digits, symbols): they make passwords harder to
    // remember without making them meaningfully harder to guess.
    public static bool IsValid(string password)
    {
        // Counts characters as the user sees them: an emoji is one, not two UTF-16 units.
        var length = password.EnumerateRunes().Count();
        return length is >= MinLength and <= MaxLength;
    }
}
