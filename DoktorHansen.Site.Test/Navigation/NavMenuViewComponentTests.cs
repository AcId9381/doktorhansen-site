using DoktorHansen.Site.Authentication;
using DoktorHansen.Site.Test.Infrastructure;

using FluentAssertions;

using Microsoft.Extensions.Hosting;

using Xunit;

namespace DoktorHansen.Site.Test.Navigation;

/// <summary>
/// End-to-end coverage of the header navigation menu: it renders on the home
/// page and shows exactly the links each visitor tier can reach, with the
/// current page highlighted.
/// </summary>
public sealed class NavMenuViewComponentTests(TestingWebAppFactory factory) : IClassFixture<TestingWebAppFactory>
{
    private HttpClient DevClient() =>
        factory.CreateClientForEnvironment(Environments.Development, allowAutoRedirect: false);

    private async Task<string> GetHomeHtmlAsync(HttpClient client)
    {
        var response = await client.GetAsync("/");
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync();
    }

    [Fact]
    public async Task Nav_When_Anonymous_Shows_Only_Public_Links()
    {
        // Arrange
        var client = DevClient().AsAnonymous();

        // Act
        var html = await GetHomeHtmlAsync(client);

        // Assert
        html.Should().Contain("href=\"/about\"");
        html.Should().Contain(">Home</a>");
        html.Should().NotContain("href=\"/profile\"");
        html.Should().NotContain("href=\"/admin\"");
    }

    [Fact]
    public async Task Nav_When_Authenticated_NonAdmin_Adds_Profile_But_Not_Admin()
    {
        // Arrange
        var client = DevClient().AsUser("Alice");

        // Act
        var html = await GetHomeHtmlAsync(client);

        // Assert
        html.Should().Contain("href=\"/about\"");
        html.Should().Contain("href=\"/profile\"");
        html.Should().NotContain("href=\"/admin\"");
    }

    [Fact]
    public async Task Nav_When_Admin_Shows_All_Links()
    {
        // Arrange
        var client = DevClient().AsUser("Erin", AppRoles.Admin);

        // Act
        var html = await GetHomeHtmlAsync(client);

        // Assert
        html.Should().Contain("href=\"/about\"");
        html.Should().Contain("href=\"/profile\"");
        html.Should().Contain("href=\"/admin\"");
    }

    [Fact]
    public async Task Nav_On_Home_Highlights_Home_As_Active()
    {
        // Arrange
        var client = DevClient().AsAnonymous();

        // Act
        var html = await GetHomeHtmlAsync(client);

        // Assert: the active link carries aria-current and is the Home link.
        html.Should().Contain("aria-current=\"page\"");
        html.Should().MatchRegex("<a href=\"/\"[^>]*aria-current=\"page\"[^>]*>Home</a>");
    }
}
