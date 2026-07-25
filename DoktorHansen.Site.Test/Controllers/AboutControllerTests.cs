using System.Net;

using DoktorHansen.Site.Test.Infrastructure;

using FluentAssertions;

using Microsoft.Extensions.Hosting;

using Xunit;

namespace DoktorHansen.Site.Test.Controllers;

/// <summary>
/// The public About page is reachable by everyone — anonymous or signed in —
/// and renders the bio content with the GitHub/LinkedIn links.
/// </summary>
public sealed class AboutControllerTests(TestingWebAppFactory factory) : IClassFixture<TestingWebAppFactory>
{
    private HttpClient DevClient() =>
        factory.CreateClientForEnvironment(Environments.Development, allowAutoRedirect: false);

    [Fact]
    public async Task About_When_Anonymous_Should_Return_200_With_Bio_And_Links()
    {
        // Arrange
        var client = DevClient().AsAnonymous();

        // Act
        var response = await client.GetAsync("/about");
        var html = await response.Content.ReadAsStringAsync();

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        html.Should().Contain("DoktorHansen");
        html.Should().Contain("github.com/AcId9381");
        html.Should().Contain("linkedin.com/in/mhansen90");
    }

    [Fact]
    public async Task About_When_Authenticated_Should_Also_Return_200()
    {
        // Arrange — a public page stays reachable when signed in.
        var client = DevClient().AsUser("Alice");

        // Act
        var response = await client.GetAsync("/about");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
