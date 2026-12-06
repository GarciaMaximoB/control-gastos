using ControlGastos.Core.Users;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace ControlGastos.Infrastructure.Users;

/// <summary>
/// Hashes passwords with the ASP.NET Core Identity hasher (PBKDF2-HMAC-SHA512, random salt).
/// Only the hasher is used, not the rest of Identity.
/// </summary>
public sealed class IdentityPasswordHasher : IPasswordHasher
{
    // The OWASP minimum for PBKDF2-HMAC-SHA512; the library default (100,000) is below it.
    // Raising it later makes older hashes verify as ValidButOutdated, so they get rehashed on login.
    public const int IterationCount = 220_000;

    // The Identity hasher asks for a user but never reads it.
    private static readonly object AnyUser = new();

    private readonly PasswordHasher<object> _hasher;

    public IdentityPasswordHasher()
    {
        _hasher = new PasswordHasher<object>(
            Options.Create(new PasswordHasherOptions { IterationCount = IterationCount }));
    }

    public string Hash(string password) => _hasher.HashPassword(AnyUser, password);

    public PasswordCheck Verify(string passwordHash, string password) =>
        _hasher.VerifyHashedPassword(AnyUser, passwordHash, password) switch
        {
            PasswordVerificationResult.Success => PasswordCheck.Valid,
            PasswordVerificationResult.SuccessRehashNeeded => PasswordCheck.ValidButOutdated,
            _ => PasswordCheck.Failed,
        };
}
