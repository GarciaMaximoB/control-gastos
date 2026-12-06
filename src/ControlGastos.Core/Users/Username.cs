namespace ControlGastos.Core.Users;

/// <summary>
/// Rules for usernames. Every caller normalizes first, so "Maximo" and "maximo" are the same user.
/// </summary>
public static class Username
{
    public const int MaxLength = 50;

    // Phone keyboards capitalize the first letter, and the database only accepts lowercase.
    public static string Normalize(string username) => username.Trim().ToLowerInvariant();

    // Only characters that are easy to type on a phone. Plain ASCII also rules out
    // look-alike Unicode letters, which would let two different users look identical.
    public static bool IsValid(string normalizedUsername) =>
        normalizedUsername.Length is >= 1 and <= MaxLength
        && normalizedUsername.All(IsAllowedCharacter);

    private static bool IsAllowedCharacter(char character) =>
        char.IsAsciiLetterLower(character)
        || char.IsAsciiDigit(character)
        || character is '.' or '_' or '-';
}
