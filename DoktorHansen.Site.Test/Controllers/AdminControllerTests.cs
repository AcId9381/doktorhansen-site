using System.Net;

using DoktorHansen.Site.Authentication;
using DoktorHansen.Site.Test.Infrastructure;

using FluentAssertions;

using Microsoft.Extensions.Hosting;

using Xunit;

namespace DoktorHansen.Site.Test.Controllers;

/// <summary>
/// The Admin page is gated by the <c>Admin</c> policy: anonymous users are
/// redirected to login, authenticated non-admins are denied (routed to the
/// Forbidden/403 page), and admins get the dashboard.
/// </summary>
public sealed class AdminControllerTests(TestingWebAppFactory factory) : IClassFixture<TestingWebAppFactory>
{
    private HttpClient DevClient() =>
        factory.CreateClientForEnvironment(Environments.Development, allowAutoRedirect: false);

    [Fact]
    public async Task Admin_When_Anonymous_Should_Redirect_To_Login()
    {
        // Arrange
        var client = DevClient().AsAnonymous();

        // Act
        var response = await client.GetAsync("/admin");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Redirect);
        response.Headers.Location!.ToString().Should().Contain("/auth/login");
    }

    [Fact]
    public async Task Admin_When_Authenticated_NonAdmin_Should_Be_Denied()
    {
        // Arrange — signed in, but without the Admin role.
        var client = DevClient().AsUser("Alice");

        // Act
        var response = await client.GetAsync("/admin");

        // Assert — cookie access-denied redirects non-API requests to the 403 page.
        response.StatusCode.Should().Be(HttpStatusCode.Redirect);
        response.Headers.Location!.ToString().Should().Contain("/Error/403");
    }

    [Fact]
    public async Task Admin_When_Admin_Should_Return_200()
    {
        // Arrange
        var client = DevClient().AsUser("Erin", AppRoles.Admin);

        // Act
        var response = await client.GetAsync("/admin");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
