namespace ControlGastos.Core.Users;

public enum PasswordCheck
{
    Failed,
    Valid,

    // The password is right, but the hash was made with weaker settings than the current ones:
    // the caller should hash it again and save the new hash.
    ValidButOutdated,
}

/// <summary>
/// Turns a password into a hash that can be stored, and checks a password against one.
/// Core only knows this contract; Infrastructure decides the algorithm and its settings.
/// </summary>
public interface IPasswordHasher
{
    string Hash(string password);

    PasswordCheck Verify(string passwordHash, string password);
}
