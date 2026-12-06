using Microsoft.IdentityModel.Tokens;

namespace ControlGastos.Api.Auth;

/// <summary>
/// How session tokens are signed and checked. Issuing and validation both come from here,
/// so a token is always checked with the same rules it was made with.
/// </summary>
public sealed class JwtSettings
{
    public const string SigningKeyConfigurationKey = "Jwt:SigningKey";

    // Only this API issues and reads these tokens; the values just have to match on both sides.
    public const string Issuer = "control-gastos";
    public const string Audience = "control-gastos";

    // Fixed, never renewed: after 30 days the user logs in again.
    public static readonly TimeSpan TokenLifetime = TimeSpan.FromDays(30);

    // HMAC-SHA256 needs at least 256 bits; the library rejects shorter keys too.
    private const int MinimumKeyBytes = 32;

    private readonly SymmetricSecurityKey _signingKey;

    private JwtSettings(SymmetricSecurityKey signingKey)
    {
        _signingKey = signingKey;
    }

    public static JwtSettings FromConfiguration(IConfiguration configuration)
    {
        var encodedKey = configuration[SigningKeyConfigurationKey];
        if (string.IsNullOrWhiteSpace(encodedKey))
        {
            throw new InvalidOperationException(
                $"'{SigningKeyConfigurationKey}' is not configured. Set it with dotnet user-secrets, " +
                "or JWT_SIGNING_KEY in .env for Docker (see README).");
        }

        byte[] key;
        try
        {
            key = Convert.FromBase64String(encodedKey);
        }
        catch (FormatException)
        {
            throw new InvalidOperationException(
                $"'{SigningKeyConfigurationKey}' is not valid base64. Generate a new key (see README).");
        }

        if (key.Length < MinimumKeyBytes)
        {
            throw new InvalidOperationException(
                $"'{SigningKeyConfigurationKey}' is {key.Length} bytes long; it needs at least {MinimumKeyBytes}. " +
                "Generate a new key (see README).");
        }

        return new JwtSettings(new SymmetricSecurityKey(key));
    }

    public SigningCredentials CreateSigningCredentials() => new(_signingKey, SecurityAlgorithms.HmacSha256);

    public TokenValidationParameters CreateValidationParameters() => new()
    {
        ValidIssuer = Issuer,
        ValidAudience = Audience,
        IssuerSigningKey = _signingKey,

        // Accepts only the algorithm this API signs with, whatever the token header claims.
        ValidAlgorithms = [SecurityAlgorithms.HmacSha256],

        // The default tolerates 5 minutes of clock difference between servers. This server both
        // issues and checks the token, so an expired token is rejected right away.
        ClockSkew = TimeSpan.Zero,
    };
}
