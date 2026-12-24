using System.Collections.Frozen;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace FinOpsCore.Api.Security;

public sealed class FinOpsRoleAuthHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    IConfiguration configuration)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "FinOpsRole";
    public const string RoleHeaderName = "X-FinOps-Role";
    public const string RequireAuthConfigKey = "FinOps:RequireAuth";

    public static class Roles
    {
        public const string FinOpsAdmin = "FinOpsAdmin";
        public const string FinOpsAnalyst = "FinOpsAnalyst";
        public const string CostCenterOwner = "CostCenterOwner";
    }

    private static readonly FrozenSet<string> ValidRoles = new[]
    {
        Roles.FinOpsAdmin,
        Roles.FinOpsAnalyst,
        Roles.CostCenterOwner
    }.ToFrozenSet(StringComparer.Ordinal);

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var requireAuth = bool.TryParse(configuration[RequireAuthConfigKey], out var parsed) && parsed;
        var headerRole = ResolveHeaderRole();

        string effectiveRole;
        if (requireAuth)
        {
            if (headerRole is null)
            {
                return Task.FromResult(AuthenticateResult.Fail($"Missing required header '{RoleHeaderName}'."));
            }

            if (!ValidRoles.Contains(headerRole))
            {
                return Task.FromResult(AuthenticateResult.Fail($"Invalid role '{headerRole}' in '{RoleHeaderName}'."));
            }

            effectiveRole = headerRole;
        }
        else
        {
            effectiveRole = headerRole is not null && ValidRoles.Contains(headerRole)
                ? headerRole
                : Roles.FinOpsAdmin;
        }

        var claims = new[]
        {
            new Claim(ClaimTypes.Name, effectiveRole),
            new Claim(ClaimTypes.Role, effectiveRole)
        };

        var identity = new ClaimsIdentity(claims, Scheme.Name);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, Scheme.Name);

        return Task.FromResult(AuthenticateResult.Success(ticket));
    }

    private string? ResolveHeaderRole()
    {
        if (!Request.Headers.TryGetValue(RoleHeaderName, out var values))
        {
            return null;
        }

        var candidate = values.ToString().Trim();
        return string.IsNullOrWhiteSpace(candidate) ? null : candidate;
    }
}
