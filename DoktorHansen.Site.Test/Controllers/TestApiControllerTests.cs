using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DoktorHansen.Site.Test.Infrastructure;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace DoktorHansen.Site.Test.Controllers;

public sealed class TestApiControllerTests(TestingWebAppFactory factory) : IClassFixture<TestingWebAppFactory>
{
    #region Helpers

    private HttpClient DevClient(bool followRedirects = false) =>
        factory.CreateClientForEnvironment(Environments.Development, allowAutoRedirect: followRedirects);

    private HttpClient ProdClient(bool followRedirects = false) =>
        factory.CreateClientForEnvironment(Environments.Production, allowAutoRedirect: followRedirects);

    private static async Task<ProblemDetails> ReadProblem(HttpResponseMessage responseMessage)
    {
        responseMessage.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
        var problemDetails = await responseMessage.Content.ReadFromJsonAsync<ProblemDetails>();
        problemDetails.Should().NotBeNull();
        return problemDetails!;
    }

    private static void AssertStandardProblemShape(ProblemDetails problemDetails, int status)
    {
        problemDetails.Status.Should().Be(status);
        problemDetails.Extensions.Should().NotBeNull();
        problemDetails.Extensions.Should().ContainKey("traceId");
        problemDetails.Extensions.Should().ContainKey("timestamp");
        problemDetails.Extensions.Should().ContainKey("path");
    }

    private static class Routes
    {
        public const string AuthOnly = "/api/test/auth-only";
        public const string Always401 = "/api/test/401";
        public const string NeedsRole = "/api/test/403";
        public const string AdminOnly = "/api/test/admin-only";
        public const string NotFound = "/api/test/404";
        public const string Boom = "/api/test/500";
    }

    private sealed record AuthOnlyDto(bool Ok, string? User);

    #endregion

    #region Development bahaviour

    [Fact]
    public async Task Dev_AuthOnly_When_Anonymous_Should_Return_401()
    {
        // Arrange
        var client = DevClient();

        // Act
        var response = await client.AsAnonymous().GetAsync(Routes.AuthOnly);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        response.Headers.Location.Should().BeNull();
    }

    [Fact]
    public async Task Dev_AuthOnly_When_Authenticated_Should_Return_200_And_User_Name()
    {
        // Arrange
        var client = DevClient();

        // Act
        var response = await client.AsUser("Alice").GetAsync(Routes.AuthOnly);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/json");

        var dto = await response.Content.ReadFromJsonAsync<AuthOnlyDto>();
        dto.Should().NotBeNull();
        dto!.Ok.Should().BeTrue();
        dto.User.Should().Be("Alice");
    }

    [Fact]
    public async Task Dev_Always401_Should_Return_401_NoRedirects()
    {
        // Arrange
        var client = DevClient();

        // Act
        var response = await client.AsUser("Anyone").GetAsync(Routes.Always401);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        response.Headers.Location.Should().BeNull();
    }

    [Fact]
    public async Task Dev_403_When_Authenticated_Without_Role_Should_Return_403()
    {
        // Arrange
        var client = DevClient();

        // Act
        var response = await client.AsUser("Bob").GetAsync(Routes.NeedsRole);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Dev_403_When_Authenticated_With_MasterOfUniverse_Role_Should_Return_200_And_Body()
    {
        // Arrange
        var client = DevClient();

        // Act
        var response = await client.AsUser("Carol", "MasterOfUniverse").GetAsync(Routes.NeedsRole);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        json.TryGetProperty("shouldNotSee", out var flag).Should().BeTrue();
        flag.GetBoolean().Should().BeTrue();
    }

    [Fact]
    public async Task Dev_AdminOnly_When_Anonymous_Should_Return_401()
    {
        // Arrange
        var client = DevClient();

        // Act
        var response = await client.AsAnonymous().GetAsync(Routes.AdminOnly);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Dev_AdminOnly_When_Authenticated_Without_Admin_Role_Should_Return_403()
    {
        // Arrange
        var client = DevClient();

        // Act
        var response = await client.AsUser("Dave").GetAsync(Routes.AdminOnly);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Dev_AdminOnly_When_Authenticated_With_Admin_Role_Should_Return_200()
    {
        // Arrange
        var client = DevClient();

        // Act
        var response = await client.AsUser("Erin", "Admin").GetAsync(Routes.AdminOnly);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var dto = await response.Content.ReadFromJsonAsync<AuthOnlyDto>();
        dto.Should().NotBeNull();
        dto!.Ok.Should().BeTrue();
        dto.User.Should().Be("Erin");
    }

    [Fact]
    public async Task Dev_404_Should_Return_ProblemDetails_With_404_And_Query_Extension()
    {
        // Arrange
        var client = DevClient();

        // Act
        var response = await client.AsAnonymous().GetAsync($"{Routes.NotFound}?foo=bar");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var problemDetails = await ReadProblem(response);
        problemDetails.Title.Should().Be("Not Found");
        problemDetails.Detail.Should().Be("This is a test 404 emitted by the API controller.");
        AssertStandardProblemShape(problemDetails, 404);
        problemDetails.Extensions.Should().ContainKey("query");
        problemDetails.Extensions["query"]!.ToString().Should().Be("?foo=bar");
    }

    [Fact]
    public async Task Dev_404_Without_Query_Should_Not_Include_Query_Extension()
    {
        // Arrange
        var client = DevClient();

        // Act
        var response = await client.AsAnonymous().GetAsync(Routes.NotFound);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var problemDetails = await ReadProblem(response);
        AssertStandardProblemShape(problemDetails, 404);
        problemDetails.Extensions.Should().NotContainKey("query");
    }

    [Fact]
    public async Task Dev_500_Should_Return_ProblemDetails_500()
    {
        // Arrange
        var client = DevClient();

        // Act
        var response = await client.AsAnonymous().GetAsync(Routes.Boom);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);

        var problemDetails = await ReadProblem(response);
        problemDetails.Title.Should().NotBeNullOrWhiteSpace();
        AssertStandardProblemShape(problemDetails, 500);
    }

    #endregion

    #region Production bahaviour

    [Fact]
    public async Task Prod_DevOnly_Endpoints_Should_All_Return_404()
    {
        // Arrange
        var client = ProdClient();

        // Act
        var response1 = await client.AsAnonymous().GetAsync(Routes.AuthOnly);
        var response2 = await client.AsAnonymous().GetAsync(Routes.Always401);
        var response3 = await client.AsAnonymous().GetAsync(Routes.NeedsRole);
        var response4 = await client.AsAnonymous().GetAsync(Routes.NotFound);
        var response5 = await client.AsAnonymous().GetAsync(Routes.Boom);
        var response6 = await client.AsAnonymous().GetAsync(Routes.AdminOnly);

        // Assert
        response1.StatusCode.Should().Be(HttpStatusCode.NotFound);
        response2.StatusCode.Should().Be(HttpStatusCode.NotFound);
        response3.StatusCode.Should().Be(HttpStatusCode.NotFound);
        response4.StatusCode.Should().Be(HttpStatusCode.NotFound);
        response5.StatusCode.Should().Be(HttpStatusCode.NotFound);
        response6.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    #endregion
}
