using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace SampleApp.Api.Security;

/// <summary>
/// DEMO ONLY — never use in production. Signs the caller in from request headers so the example can be
/// tried without an identity server:
/// <c>X-Demo-User</c>, <c>X-Demo-Permissions</c> (e.g. <c>crud:*</c>), <c>X-Demo-Roles</c> (e.g. <c>admin</c>),
/// <c>X-Demo-Tenants</c> (e.g. <c>1,2</c>); choose the active tenant with <c>X-Tenant</c>.
/// Replace with real authentication (JWT bearer, cookies, OpenID Connect) in a real app.
/// </summary>
public sealed class DemoAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "Demo";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var user = Request.Headers["X-Demo-User"].ToString();
        if (string.IsNullOrEmpty(user))
            return Task.FromResult(AuthenticateResult.NoResult());

        var claims = new List<Claim> { new(ClaimTypes.Name, user) };
        claims.AddRange(Split("X-Demo-Permissions").Select(p => new Claim("permission", p)));
        claims.AddRange(Split("X-Demo-Roles").Select(r => new Claim(ClaimTypes.Role, r)));
        claims.AddRange(Split("X-Demo-Tenants").Select(t => new Claim("tenant_id", t)));

        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, SchemeName));
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, SchemeName)));
    }

    private string[] Split(string header) =>
        Request.Headers[header].ToString().Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
