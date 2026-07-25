using System.Net;
using FluentAssertions;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace DoktorHansen.WebInfra.Test;

public sealed class DevelopmentOnlyMiddlewareTests : IDisposable
{
    private readonly List<IHost> _hosts = [];

    private async Task<HttpClient> CreateClientAsync(
        string environment,
        bool addAuth = false,
        bool devOnlyEndpointRequiresAuth = false,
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

                            endpoints.MapGet("/public", async ctx => await ctx.Response.WriteAsync("ok"));

                            var devEndpoint = endpoints.MapGet("/dev", async ctx => await ctx.Response.WriteAsync("dev-ok"))
                                .WithMetadata(new DevelopmentOnlyAttribute());

                            if (devOnlyEndpointRequiresAuth)
                            {
                                devEndpoint.RequireAuthorization();
                            }
                        });
                    });
            })
            .StartAsync();

        _hosts.Add(host);

        return host.GetTestClient();
    }

    [Fact]
    public async Task Development_DevEndpoint_Should_PassThrough_200()
    {
        // Arrange
        var client = await CreateClientAsync(Environments.Development);

        // Act
        var response = await client.GetAsync("/dev");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Production_DevEndpoint_Should_Be_404()
    {
        // Arrange
        var client = await CreateClientAsync(Environments.Production);

        // Act
        var res = await client.GetAsync("/dev");

        // Assert
        res.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Production_PublicEndpoint_Should_Still_Work_200()
    {
        // Arrange
        var client = await CreateClientAsync(Environments.Production);

        // Act
        var response = await client.GetAsync("/public");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Production_DevEndpoint_WithAuthorize_MiddlewareBeforeAuth_Should_Return_404()
    {
        // Arrange
        var client = await CreateClientAsync(
            environment: Environments.Production,
            addAuth: true,
            devOnlyEndpointRequiresAuth: true,
            middlewareBeforeAuth: true
        );

        // Act
        var response = await client.GetAsync("/dev");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Production_DevEndpoint_WithAuthorize_MiddlewareAfterAuth_Should_Redirect_302()
    {
        // Arrange
        var client = await CreateClientAsync(
            environment: Environments.Production,
            addAuth: true,
            devOnlyEndpointRequiresAuth: true,
            middlewareBeforeAuth: false
        );

        // Act
        var response = await client.GetAsync("/dev");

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
