using System.Net;
using FluentAssertions;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace DoktorHansen.WebInfra.Test;

[Route("api/devonly")]
[DevelopmentOnly]
public sealed class DevOnlyControllerTests : ControllerBase
{
    [HttpGet("ping")]
    public IActionResult Ping() => Ok("devonly-ok");

    [HttpGet("secure-ping")]
    [Authorize]
    public IActionResult SecurePing() => Ok("devonly-secure-ok");
}

[Route("api/public")]
public sealed class PublicControllerTests : ControllerBase
{
    [HttpGet("ping")]
    public IActionResult Ping() => Ok("public-ok");
}

public sealed class DevelopmentOnlyMiddlewareControllerLevelTests : IDisposable
{
    private readonly List<IHost> _hosts = [];

    private async Task<HttpClient> CreateClientAsync(
        string environment,
        bool addAuth = false,
        bool middlewareBeforeAuth = true)
    {
        var host = await new HostBuilder()
            .ConfigureWebHost(webBuilder =>
            {
                webBuilder
                    .UseTestServer()
                    .UseEnvironment(environment)
                    .ConfigureServices(services =>
                    {
                        services.AddRouting();

                        services.AddControllers()
                            .AddApplicationPart(typeof(DevOnlyControllerTests).Assembly);

                        if (addAuth)
                        {
                            services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
                                .AddCookie(o =>
                                {
                                    o.LoginPath = "/login";
                                    o.AccessDeniedPath = "/denied";
                                });
                            services.AddAuthorization();
                        }
                    })
                    .Configure(app =>
                    {
                        app.UseRouting();

                        if (middlewareBeforeAuth)
                        {
                            app.UseDevelopmentOnlyEndpoints();
                        }

                        if (addAuth)
                        {
                            app.UseAuthentication();
                            app.UseAuthorization();
                        }

                        if (!middlewareBeforeAuth)
                        {
                            app.UseDevelopmentOnlyEndpoints();
                        }

                        app.UseEndpoints(endpoints =>
                        {
                            endpoints.MapGet("/login", async ctx =>
                            {
                                ctx.Response.StatusCode = StatusCodes.Status200OK;
                                await ctx.Response.WriteAsync("login");
                            });

                            endpoints.MapControllers();
                        });
                    });
            })
            .StartAsync();

        _hosts.Add(host);

        return host.GetTestClient();
    }

    [Fact]
    public async Task Development_ControllerLevel_DevOnly_Action_Should_Return_200()
    {
        // Arrange
        var client = await CreateClientAsync(Environments.Development);

        // Act
        var response = await client.GetAsync("/api/devonly/ping");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Development_Public_Controller_Action_Should_Return_200()
    {
        // Arrange
        var client = await CreateClientAsync(Environments.Development);

        // Act
        var response = await client.GetAsync("/api/public/ping");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Production_ControllerLevel_DevOnly_Action_Should_Return_404()
    {
        // Arrange
        var client = await CreateClientAsync(Environments.Production);

        // Act
        var response = await client.GetAsync("/api/devonly/ping");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Production_Public_Controller_Action_Should_Return_200()
    {
        // Arrange
        var client = await CreateClientAsync(Environments.Production);

        // Act
        var response = await client.GetAsync("/api/public/ping");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Production_DevOnly_Secure_Action_MiddlewareBeforeAuth_Should_Return_404()
    {
        // Arrange
        var client = await CreateClientAsync(
            environment: Environments.Production,
            addAuth: true,
            middlewareBeforeAuth: true);

        // Act
        var response = await client.GetAsync("/api/devonly/secure-ping");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Production_DevOnly_Secure_Action_MiddlewareAfterAuth_Should_Redirect_302()
    {
        // Arrange
        var client = await CreateClientAsync(
            environment: Environments.Production,
            addAuth: true,
            middlewareBeforeAuth: false);

        // Act
        var response = await client.GetAsync("/api/devonly/secure-ping");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Found);
        response.Headers.Location.Should().NotBeNull();
        response.Headers.Location!.ToString().Should().Contain("/login");
    }

    public void Dispose()
    {
        foreach (var host in _hosts)
        {
            host.Dispose();
        }
    }
}
