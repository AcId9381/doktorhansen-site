using System.Net;
using DoktorHansen.Site.Test.Infrastructure;
using FluentAssertions;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace DoktorHansen.Site.Test.Controllers;

public sealed class ErrorControllerTests(TestingWebAppFactory factory) : IClassFixture<TestingWebAppFactory>
{
    private readonly HttpClient _client = factory.CreateClient(new WebApplicationFactoryClientOptions
    {
        AllowAutoRedirect = false
    });

    [Fact]
    public async Task Error_Should_Render_View_With_Status200()
    {
        // Act
        var resp = await _client.AsAnonymous().GetAsync("/error");

        // Assert
        resp.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Theory]
    [InlineData(401)]
    [InlineData(403)]
    public async Task HttpStatusError_401_403_Should_Render_Forbidden_View_With_Status200(int code)
    {
        // Act
        var resp = await _client.AsAnonymous().GetAsync($"/error/{code}");

        // Assert
        resp.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task HttpStatusError_404_Should_Render_NotFound_View_With_Status200()
    {
        // Act
        var resp = await _client.AsAnonymous().GetAsync("/error/404");

        // Assert
        resp.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ErrorPage_Should_Not_Render_The_Theme_Family_Picker()
    {
        // The footer theme-family picker lives only in the main _Layout. Error
        // views use _ErrorLayout (no footer), so the picker must not appear
        // there — verified against the home page, which does render it.
        var home = await _client.AsAnonymous().GetAsync("/");
        var homeBody = await home.Content.ReadAsStringAsync();
        homeBody.Should().Contain("id=\"theme-family\"", "the picker lives in the main layout footer");

        var error = await _client.AsAnonymous().GetAsync("/error");
        error.StatusCode.Should().Be(HttpStatusCode.OK);
        var errorBody = await error.Content.ReadAsStringAsync();
        errorBody.Should().NotContain("id=\"theme-family\"", "error pages use _ErrorLayout, which has no picker");
    }

    [Fact]
    public async Task Dev_TestAuthorize_When_Anonymous_Should_Redirect_To_Login()
    {
        // Act
        var resp = await _client.AsAnonymous().GetAsync("/error/test/auth");

        // Assert
        resp.StatusCode.Should().Be(HttpStatusCode.Redirect); // 302
        resp.Headers.Location.Should().NotBeNull();
        resp.Headers.Location!.ToString().Should().Contain("/auth/login"); // cookie LoginPath
    }

    [Fact]
    public async Task Dev_TestAuthorize_When_Authenticated_Should_Return_200()
    {
        // Act
        var resp = await _client.AsUser("Alice").GetAsync("/error/test/auth");

        // Assert
        resp.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Dev_UnauthorizedTest_Should_Return_401()
    {
        // Act
        var resp = await _client.AsUser("Anyone").GetAsync("/error/test/401");

        // Assert
        resp.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Dev_TestForbidden_When_Anonymous_Should_Redirect_To_Login()
    {
        // Act
        var resp = await _client.AsAnonymous().GetAsync("/error/test/403");

        // Assert
        resp.StatusCode.Should().Be(HttpStatusCode.Redirect);
        resp.Headers.Location.Should().NotBeNull();
    }

    [Fact]
    public async Task Dev_TestForbidden_When_Authenticated_Without_Role_Should_Redirect_To_AccessDenied()
    {
        // Act
        var resp = await _client.AsUser("Bob" /* no roles */).GetAsync("/error/test/403");

        // Assert
        resp.StatusCode.Should().Be(HttpStatusCode.Redirect); // 302
        resp.Headers.Location.Should().NotBeNull();
        resp.Headers.Location!.ToString().Should().Contain("/Error/403"); // cookie AccessDeniedPath
    }

    [Fact]
    public async Task Dev_TestForbidden_When_Authenticated_With_MasterOfUniverse_Role_Should_Return_200()
    {
        // Act
        var resp = await _client.AsUser("Carol", "MasterOfUniverse").GetAsync("/error/test/403");

        // Assert
        resp.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Dev_TestException_Should_Produce_500_Error()
    {
        // Act
        var resp = await _client.AsAnonymous().GetAsync("/error/test/500");

        // Assert
        resp.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
    }

    [Fact]
    public async Task Prod_DevOnly_Endpoints_Should_Return_404()
    {
        // Arrange
        var prodClient = factory.CreateClientForEnvironment(Environments.Production, allowAutoRedirect: false);

        // Act
        var r1 = await prodClient.AsAnonymous().GetAsync("/error/test/auth");
        var r2 = await prodClient.AsAnonymous().GetAsync("/error/test/401");
        var r3 = await prodClient.AsAnonymous().GetAsync("/error/test/403");
        var r4 = await prodClient.AsAnonymous().GetAsync("/error/test/500");

        // Assert
        r1.StatusCode.Should().Be(HttpStatusCode.NotFound);
        r2.StatusCode.Should().Be(HttpStatusCode.NotFound);
        r3.StatusCode.Should().Be(HttpStatusCode.NotFound);
        r4.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Prod_DevOnly_Endpoint_Is_Indistinguishable_From_Unmapped_Route()
    {
        // Arrange
        var prodClient = factory.CreateClientForEnvironment(Environments.Production, allowAutoRedirect: false);

        // Act
        var devOnly = await prodClient.AsAnonymous().GetAsync("/error/test/500");
        var unmapped = await prodClient.AsAnonymous().GetAsync("/this-route-does-not-exist");

        // Assert — a DevelopmentOnly endpoint must be indistinguishable from a
        // route that was never mapped: same status AND same rendered body, so
        // nothing reveals that the endpoint exists.
        devOnly.StatusCode.Should().Be(HttpStatusCode.NotFound);
        unmapped.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var devOnlyBody = await devOnly.Content.ReadAsStringAsync();
        var unmappedBody = await unmapped.Content.ReadAsStringAsync();

        devOnlyBody.Should().Be(unmappedBody);
        devOnlyBody.Should().Contain("Page Not Found"); // the styled NotFound view, not a bare 404
    }

    [Fact]
    public async Task Prod_Normal_Error_Routes_Should_Work()
    {
        // Arrange
        var prodClient = factory.CreateClientForEnvironment(Environments.Production, allowAutoRedirect: false);

        // Act
        var e = await prodClient.AsAnonymous().GetAsync("/error");
        var n = await prodClient.AsAnonymous().GetAsync("/error/404");

        // Assert
        e.StatusCode.Should().Be(HttpStatusCode.OK);
        n.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
