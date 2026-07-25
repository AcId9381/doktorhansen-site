using System.Net;
using DoktorHansen.Site.Authentication;
using FluentAssertions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Xunit;

namespace DoktorHansen.Site.Test.Controllers;

public sealed class AuthControllerTests(TestingWebAppFactory factory) : IClassFixture<TestingWebAppFactory>
{
    private HttpClient DevClient() =>
        factory.CreateClientForEnvironment(Environments.Development, allowAutoRedirect: false);

    private HttpClient ProdClient() =>
        factory.CreateClientForEnvironment(Environments.Production, allowAutoRedirect: false);

    [Fact]
    public async Task Dev_StubLogin_Should_SignIn_And_Redirect_Home()
    {
        // Arrange
        var client = DevClient();

        // Act
        var response = await client.GetAsync("/auth/login");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Redirect);
        response.Headers.Location?.OriginalString.Should().Be("/");
        response.Headers.GetValues("Set-Cookie")
            .Should().Contain(cookie => cookie.StartsWith(".DoktorHansen.Site"));
    }

    [Fact]
    public async Task Dev_StubLogin_With_Role_Should_SignIn_And_Redirect_Home()
    {
        // Arrange — an explicit non-admin role still yields a cookie session.
        var client = DevClient();

        // Act
        var response = await client.GetAsync("/auth/login?role=User");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Redirect);
        response.Headers.Location?.OriginalString.Should().Be("/");
        response.Headers.GetValues("Set-Cookie")
            .Should().Contain(cookie => cookie.StartsWith(".DoktorHansen.Site"));
    }

    [Fact]
    public async Task Dev_StubLogin_With_Role_Should_Honour_Local_ReturnUrl()
    {
        // Arrange — role and returnUrl combine as expected.
        var client = DevClient();

        // Act
        var response = await client.GetAsync("/auth/login?role=User&returnUrl=/dashboard");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Redirect);
        response.Headers.Location?.OriginalString.Should().Be("/dashboard");
    }

    [Fact]
    public async Task Dev_StubLogin_With_Unknown_Role_Should_Return_400()
    {
        // Arrange — the role value is validated; an unknown role is rejected
        // rather than silently signing in as Admin.
        var client = DevClient();

        // Act
        var response = await client.GetAsync("/auth/login?role=SuperUser");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Headers.Contains("Set-Cookie").Should().BeFalse();
    }

    [Fact]
    public async Task Dev_StubLogin_Should_Honour_Local_ReturnUrl()
    {
        // Arrange
        var client = DevClient();

        // Act
        var response = await client.GetAsync("/auth/login?returnUrl=/dashboard");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Redirect);
        response.Headers.Location?.OriginalString.Should().Be("/dashboard");
    }

    [Fact]
    public async Task Dev_StubLogin_Should_Reject_NonLocal_ReturnUrl()
    {
        // Arrange
        var client = DevClient();

        // Act — open-redirect guard: an absolute off-site URL falls back to home.
        var response = await client.GetAsync("/auth/login?returnUrl=https://evil.example.com");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Redirect);
        response.Headers.Location?.OriginalString.Should().Be("/");
    }

    [Fact]
    public async Task Dev_Challenge_Should_Fall_Back_To_Stub_Login()
    {
        // Arrange — OIDC is not wired in Development, so /auth/challenge bounces
        // to the stub login rather than trying to reach Google.
        var client = DevClient();

        // Act
        var response = await client.GetAsync("/auth/challenge?returnUrl=/dashboard");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Redirect);
        response.Headers.Location?.OriginalString.Should().Be("/auth/login?returnUrl=%2Fdashboard");
    }

    [Fact]
    public async Task Prod_StubLogin_Should_Return_404()
    {
        // Arrange — the [DevelopmentOnly] stub is hidden outside Development.
        var client = ProdClient();

        // Act
        var response = await client.GetAsync("/auth/login");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public void Prod_Interactive_Challenge_Should_Stay_On_Cookie_Scheme()
    {
        // A cookie challenge keeps /api returning 401 (see the cookie's
        // OnRedirectToLogin) instead of redirecting API clients to Google. OIDC
        // is only challenged explicitly by AuthController, never as the default.
        using var prodFactory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(Environments.Production);
            builder.UseSolutionRelativeContentRoot("DoktorHansen.Site");
        });

        var options = prodFactory.Services
            .GetRequiredService<IOptions<AuthenticationOptions>>().Value;

        // A null DefaultChallengeScheme falls back to DefaultScheme; either way
        // the effective interactive challenge must be the cookie, never OIDC.
        var effectiveChallenge = options.DefaultChallengeScheme ?? options.DefaultScheme;
        effectiveChallenge.Should().Be(AuthSchemes.Cookie);
    }

    [Fact]
    public void Prod_Missing_ClientSecret_Should_Fail_At_Startup()
    {
        // A misconfiguration (e.g. the k8s Secret not mounted) must fail fast at
        // boot via ValidateOnStart, not lazily on the first login challenge.
        using var factoryMissingSecret = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(Environments.Production);
            builder.UseSolutionRelativeContentRoot("DoktorHansen.Site");
            builder.ConfigureAppConfiguration(config =>
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Oidc:ClientSecret"] = ""
                }));
        });

        // Resolving Services builds and starts the host, triggering validation.
        var start = () => factoryMissingSecret.Services;

        start.Should().Throw<OptionsValidationException>()
            .Which.Message.Should().Contain("Oidc:ClientSecret");
    }
}
