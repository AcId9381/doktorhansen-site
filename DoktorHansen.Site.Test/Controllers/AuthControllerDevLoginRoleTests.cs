using System.Security.Claims;
using DoktorHansen.Site.Authentication;
using DoktorHansen.Site.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NSubstitute;
using Xunit;

namespace DoktorHansen.Site.Test.Controllers;

/// <summary>
/// Direct unit tests over the dev-stub login's role selection. These inspect the
/// principal the controller signs into the cookie, which the HTTP-level tests
/// can't see through the cookie's encryption. The <c>[DevelopmentOnly]</c> 404
/// gating and redirect behaviour are covered by <see cref="AuthControllerTests"/>.
/// </summary>
public sealed class AuthControllerDevLoginRoleTests
{
    /// <summary>Captures the principal passed to <c>SignInAsync</c> instead of issuing a cookie.</summary>
    private sealed class CapturingAuthService : IAuthenticationService
    {
        public ClaimsPrincipal? SignedInPrincipal { get; private set; }
        public string? SignInScheme { get; private set; }

        public Task SignInAsync(
            HttpContext context, string? scheme, ClaimsPrincipal principal, AuthenticationProperties? properties)
        {
            SignInScheme = scheme;
            SignedInPrincipal = principal;
            return Task.CompletedTask;
        }

        public Task<AuthenticateResult> AuthenticateAsync(HttpContext context, string? scheme) =>
            Task.FromResult(AuthenticateResult.NoResult());

        public Task ChallengeAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) =>
            Task.CompletedTask;

        public Task ForbidAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) =>
            Task.CompletedTask;

        public Task SignOutAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) =>
            Task.CompletedTask;
    }

    private static (AuthController controller, CapturingAuthService auth) CreateController()
    {
        var auth = new CapturingAuthService();

        var services = new ServiceCollection();
        services.AddSingleton<IAuthenticationService>(auth);

        var http = new DefaultHttpContext { RequestServices = services.BuildServiceProvider() };

        var env = Substitute.For<IWebHostEnvironment>();
        env.EnvironmentName.Returns(Environments.Development);

        var controller = new AuthController(env)
        {
            ControllerContext = new ControllerContext { HttpContext = http }
        };

        // Url is needed by the open-redirect guard (Url.IsLocalUrl); a bare
        // UrlHelper resolves that without routing being configured.
        controller.Url = new UrlHelper(
            new ActionContext(http, new RouteData(), new ControllerActionDescriptor()));

        return (controller, auth);
    }

    [Fact]
    public async Task DevLogin_Default_Should_SignIn_As_Admin()
    {
        // Arrange — the bare /auth/login keeps its historical Admin behaviour.
        var (controller, auth) = CreateController();

        // Act
        var result = await controller.DevLogin();

        // Assert
        result.Should().BeOfType<LocalRedirectResult>();
        auth.SignInScheme.Should().Be(AuthSchemes.Cookie);
        auth.SignedInPrincipal.Should().NotBeNull();
        auth.SignedInPrincipal!.IsInRole("Admin").Should().BeTrue();
        auth.SignedInPrincipal.IsInRole("User").Should().BeFalse();
    }

    [Fact]
    public async Task DevLogin_Role_User_Should_SignIn_As_NonAdmin()
    {
        // Arrange
        var (controller, auth) = CreateController();

        // Act
        var result = await controller.DevLogin(role: "User");

        // Assert
        result.Should().BeOfType<LocalRedirectResult>();
        auth.SignedInPrincipal.Should().NotBeNull();
        auth.SignedInPrincipal!.IsInRole("User").Should().BeTrue();
        auth.SignedInPrincipal.IsInRole("Admin").Should().BeFalse();
    }

    [Theory]
    [InlineData("admin", "Admin")]
    [InlineData("USER", "User")]
    [InlineData("  User  ", "User")]
    public async Task DevLogin_Role_Should_Match_CaseInsensitively_And_Canonicalise(
        string requested, string expectedRole)
    {
        // Arrange
        var (controller, auth) = CreateController();

        // Act
        await controller.DevLogin(role: requested);

        // Assert — the canonical role claim is used regardless of input casing.
        auth.SignedInPrincipal.Should().NotBeNull();
        auth.SignedInPrincipal!.IsInRole(expectedRole).Should().BeTrue();
    }

    [Fact]
    public async Task DevLogin_Unknown_Role_Should_Return_400_And_Not_SignIn()
    {
        // Arrange
        var (controller, auth) = CreateController();

        // Act — an explicit but unknown role is rejected rather than silently
        // granting Admin.
        var result = await controller.DevLogin(role: "SuperUser");

        // Assert
        result.Should().BeOfType<BadRequestObjectResult>();
        auth.SignedInPrincipal.Should().BeNull();
    }
}
