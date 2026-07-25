using System.Net;
using System.Security.Claims;

using DoktorHansen.Site.Authentication;
using DoktorHansen.Site.Controllers;
using DoktorHansen.Site.Models;
using DoktorHansen.Site.Test.Infrastructure;

using FluentAssertions;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;

using Xunit;

namespace DoktorHansen.Site.Test.Controllers;

/// <summary>
/// The authenticated My Profile page: anonymous requests are redirected to
/// login, signed-in users see their name and roles. Includes a direct unit test
/// over the view model the controller builds from the current principal.
/// </summary>
public sealed class ProfileControllerTests(TestingWebAppFactory factory) : IClassFixture<TestingWebAppFactory>
{
    private HttpClient DevClient() =>
        factory.CreateClientForEnvironment(Environments.Development, allowAutoRedirect: false);

    [Fact]
    public async Task Profile_When_Anonymous_Should_Redirect_To_Login()
    {
        // Arrange
        var client = DevClient().AsAnonymous();

        // Act
        var response = await client.GetAsync("/profile");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Redirect);
        response.Headers.Location!.ToString().Should().Contain("/auth/login");
    }

    [Fact]
    public async Task Profile_When_Authenticated_Should_Return_200_With_Name()
    {
        // Arrange
        var client = DevClient().AsUser("Alice");

        // Act
        var response = await client.GetAsync("/profile");
        var html = await response.Content.ReadAsStringAsync();

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        html.Should().Contain("Alice");
    }

    [Fact]
    public void Index_Should_Build_Model_From_Principal_With_Sorted_Roles()
    {
        // Arrange — an authenticated principal with roles in non-sorted order.
        var identity = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.Name, "Erin"),
                new Claim(ClaimTypes.Role, "User"),
                new Claim(ClaimTypes.Role, AppRoles.Admin)
            ],
            authenticationType: "TestAuth");

        var sut = new ProfileController
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
            }
        };

        // Act
        var result = sut.Index() as ViewResult;

        // Assert
        result.Should().NotBeNull();
        var model = result!.Model.As<ProfileViewModel>();
        model.Name.Should().Be("Erin");
        model.Roles.Should().Equal("Admin", "User");
    }
}
