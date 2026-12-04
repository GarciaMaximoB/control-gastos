using System.Security.Claims;
using ControlGastos.Core.Users;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace ControlGastos.Api.Auth;

public sealed record SessionToken(string Value, DateTimeOffset ExpiresAt);

/// <summary>
/// Creates the signed token (a JWT) that proves who the user is on later requests.
/// </summary>
public sealed class SessionTokenIssuer
{
    private readonly JwtSettings _settings;
    private readonly JsonWebTokenHandler _tokenHandler = new();

    public SessionTokenIssuer(JwtSettings settings)
    {
        _settings = settings;
    }

    public SessionToken Issue(AuthenticatedUser user)
    {
        var expiresAt = DateTimeOffset.UtcNow + JwtSettings.TokenLifetime;

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = JwtSettings.Issuer,
            Audience = JwtSettings.Audience,
            Expires = expiresAt.UtcDateTime,
            SigningCredentials = _settings.CreateSigningCredentials(),

            // A JWT is signed, not encrypted: anyone holding it can read these claims.
            // They only say who the user is, never anything secret.
            Subject = new ClaimsIdentity(
            [
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Name, user.Username),
            ]),
        };

        return new SessionToken(_tokenHandler.CreateToken(descriptor), expiresAt);
    }
}
