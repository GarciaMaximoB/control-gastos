using System.Security.Claims;
using ControlGastos.Api.Auth;
using ControlGastos.Core.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.JsonWebTokens;

namespace ControlGastos.Api.Controllers;

public sealed record LoginRequest(string Username, string Password);

public sealed record SessionResponse(string Username);

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    public const string LoginRateLimitPolicy = "login";

    private readonly LoginService _loginService;
    private readonly SessionTokenIssuer _tokenIssuer;
    private readonly IHostEnvironment _environment;

    public AuthController(LoginService loginService, SessionTokenIssuer tokenIssuer, IHostEnvironment environment)
    {
        _loginService = loginService;
        _tokenIssuer = tokenIssuer;
        _environment = environment;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(LoginRateLimitPolicy)]
    public async Task<ActionResult<SessionResponse>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var user = await _loginService.AuthenticateAsync(request.Username, request.Password, cancellationToken);
        if (user is null)
        {
            // The same answer for an unknown user and a wrong password.
            return Unauthorized();
        }

        SessionCookie.Append(Response, _tokenIssuer.Issue(user), _environment);
        return Ok(new SessionResponse(user.Username));
    }

    // Anonymous so that logging out works even when the cookie holds an expired or invalid token.
    [HttpPost("logout")]
    [AllowAnonymous]
    public IActionResult Logout()
    {
        SessionCookie.Delete(Response, _environment);
        return NoContent();
    }

    // Lets the web find out whether there is a session, since JavaScript cannot read the cookie.
    [HttpGet("me")]
    public ActionResult<SessionResponse> Me()
    {
        // User holds the claims of the validated token: only the API could have signed them,
        // so they are trusted. Who the user is never comes from the request body or URL.
        var username = User.FindFirstValue(JwtRegisteredClaimNames.Name);

        return username is null ? Unauthorized() : Ok(new SessionResponse(username));
    }
}
