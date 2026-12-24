using System.Security.Claims;
using System.Text.Encodings.Web;
using FinOpsCore.Api.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace FinOpsCore.UnitTests;

public sealed class FinOpsRoleAuthHandlerTests
{
    [Theory]
    [InlineData(FinOpsRoleAuthHandler.Roles.FinOpsAdmin)]
    [InlineData(FinOpsRoleAuthHandler.Roles.FinOpsAnalyst)]
    [InlineData(FinOpsRoleAuthHandler.Roles.CostCenterOwner)]
    public async Task AuthenticateAsync_WhenRequireAuthTrueAndValidRoleHeader_SucceedsWithExpectedRoleClaim(string role)
    {
        var context = new DefaultHttpContext();
        context.Request.Headers[FinOpsRoleAuthHandler.RoleHeaderName] = role;

        var handler = await CreateInitializedHandlerAsync(
            context,
            new Dictionary<string, string?> { [FinOpsRoleAuthHandler.RequireAuthConfigKey] = "true" });

        var result = await handler.AuthenticateAsync();

        Assert.True(result.Succeeded);
        Assert.NotNull(result.Principal);
        Assert.Equal(FinOpsRoleAuthHandler.SchemeName, result.Ticket?.AuthenticationScheme);
        Assert.True(result.Principal.IsInRole(role));
        Assert.Equal(role, result.Principal.FindFirst(ClaimTypes.Role)?.Value);
        Assert.Equal(role, result.Principal.Identity?.Name);
    }

    [Fact]
    public async Task AuthenticateAsync_WhenRequireAuthTrueAndHeaderMissing_Fails()
    {
        var context = new DefaultHttpContext();
        var handler = await CreateInitializedHandlerAsync(
            context,
            new Dictionary<string, string?> { [FinOpsRoleAuthHandler.RequireAuthConfigKey] = "true" });

        var result = await handler.AuthenticateAsync();

        Assert.False(result.Succeeded);
        Assert.NotNull(result.Failure);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("UnauthorizedRole")]
    [InlineData("finopsadmin")]
    public async Task AuthenticateAsync_WhenRequireAuthTrueAndHeaderInvalid_Fails(string invalidRole)
    {
        var context = new DefaultHttpContext();
        context.Request.Headers[FinOpsRoleAuthHandler.RoleHeaderName] = invalidRole;

        var handler = await CreateInitializedHandlerAsync(
            context,
            new Dictionary<string, string?> { [FinOpsRoleAuthHandler.RequireAuthConfigKey] = "true" });

        var result = await handler.AuthenticateAsync();

        Assert.False(result.Succeeded);
        Assert.NotNull(result.Failure);
    }

    [Fact]
    public async Task AuthenticateAsync_WhenRequireAuthFalseAndHeaderMissing_SucceedsWithDefaultFinOpsAdminClaim()
    {
        var context = new DefaultHttpContext();
        var handler = await CreateInitializedHandlerAsync(
            context,
            new Dictionary<string, string?> { [FinOpsRoleAuthHandler.RequireAuthConfigKey] = "false" });

        var result = await handler.AuthenticateAsync();

        Assert.True(result.Succeeded);
        Assert.NotNull(result.Principal);
        Assert.True(result.Principal.IsInRole(FinOpsRoleAuthHandler.Roles.FinOpsAdmin));
        Assert.Equal(FinOpsRoleAuthHandler.Roles.FinOpsAdmin, result.Principal.FindFirst(ClaimTypes.Role)?.Value);
    }

    [Fact]
    public async Task AuthenticateAsync_WhenRequireAuthNotConfiguredAndHeaderMissing_DefaultsToFalseAndGrantsFinOpsAdmin()
    {
        var context = new DefaultHttpContext();
        var handler = await CreateInitializedHandlerAsync(context, new Dictionary<string, string?>());

        var result = await handler.AuthenticateAsync();

        Assert.True(result.Succeeded);
        Assert.NotNull(result.Principal);
        Assert.True(result.Principal.IsInRole(FinOpsRoleAuthHandler.Roles.FinOpsAdmin));
    }

    [Fact]
    public async Task AuthenticateAsync_WhenRequireAuthFalseAndValidHeaderProvided_UsesProvidedRole()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers[FinOpsRoleAuthHandler.RoleHeaderName] = FinOpsRoleAuthHandler.Roles.FinOpsAnalyst;

        var handler = await CreateInitializedHandlerAsync(
            context,
            new Dictionary<string, string?> { [FinOpsRoleAuthHandler.RequireAuthConfigKey] = "false" });

        var result = await handler.AuthenticateAsync();

        Assert.True(result.Succeeded);
        Assert.NotNull(result.Principal);
        Assert.True(result.Principal.IsInRole(FinOpsRoleAuthHandler.Roles.FinOpsAnalyst));
        Assert.Equal(FinOpsRoleAuthHandler.Roles.FinOpsAnalyst, result.Principal.FindFirst(ClaimTypes.Role)?.Value);
    }

    private static async Task<FinOpsRoleAuthHandler> CreateInitializedHandlerAsync(
        HttpContext context,
        IReadOnlyDictionary<string, string?> configValues)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(configValues)
            .Build();

        var handler = new FinOpsRoleAuthHandler(
            new StaticOptionsMonitor(new AuthenticationSchemeOptions()),
            NullLoggerFactory.Instance,
            UrlEncoder.Default,
            configuration);

        var scheme = new AuthenticationScheme(
            FinOpsRoleAuthHandler.SchemeName,
            displayName: null,
            typeof(FinOpsRoleAuthHandler));

        await handler.InitializeAsync(scheme, context);
        return handler;
    }

    private sealed class StaticOptionsMonitor(AuthenticationSchemeOptions value)
        : IOptionsMonitor<AuthenticationSchemeOptions>
    {
        public AuthenticationSchemeOptions CurrentValue => value;

        public AuthenticationSchemeOptions Get(string? name) => value;

        public IDisposable? OnChange(Action<AuthenticationSchemeOptions, string?> listener) => null;
    }
}
