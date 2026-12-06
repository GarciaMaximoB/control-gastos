namespace ControlGastos.Api.Auth;

/// <summary>
/// The cookie that carries the session token. Setting and deleting it share the same options:
/// the browser only deletes a cookie whose path and attributes match the ones it was set with.
/// </summary>
public static class SessionCookie
{
    public const string Name = "session";

    public static void Append(HttpResponse response, SessionToken token, IHostEnvironment environment)
    {
        var options = CreateOptions(environment);

        // Without an expiry the browser forgets the cookie when it closes, and the user
        // would log in again long before the token expires.
        options.Expires = token.ExpiresAt;

        response.Cookies.Append(Name, token.Value, options);
    }

    public static void Delete(HttpResponse response, IHostEnvironment environment) =>
        response.Cookies.Delete(Name, CreateOptions(environment));

    public static CookieOptions CreateOptions(IHostEnvironment environment) => new()
    {
        // JavaScript cannot read it, so a script injected into the page cannot steal the session.
        HttpOnly = true,

        // Only sent over HTTPS. Development is the exception: the web is opened from the phone
        // over plain http on the local network, and the browser would refuse a Secure cookie there.
        Secure = !environment.IsDevelopment(),

        // Never sent on requests that start on another site, which blocks cross-site request forgery.
        SameSite = SameSiteMode.Strict,
        Path = "/",
    };
}
