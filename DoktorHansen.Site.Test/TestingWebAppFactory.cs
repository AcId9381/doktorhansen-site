using DoktorHansen.Site.Test.Infrastructure;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace DoktorHansen.Site.Test;

public sealed class TestingWebAppFactory : WebApplicationFactory<Program>
{
    public HttpClient CreateClientForEnvironment(string environmentName, bool allowAutoRedirect = false) =>
        WithWebHostBuilder(b =>
            {
                b.UseEnvironment(environmentName);
                b.UseSolutionRelativeContentRoot("DoktorHansen.Site");
            })
            .CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = allowAutoRedirect });

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder
            .UseEnvironment(Environments.Development)
            .UseSolutionRelativeContentRoot("DoktorHansen.Site");

        // Supply a placeholder OIDC client secret so a Production-environment test
        // host boots past AddAppAuthentication's fail-fast config check. The real
        // secret comes from user-secrets / a k8s Secret; tests never reach Google.
        builder.ConfigureAppConfiguration(config =>
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Oidc:ClientSecret"] = "test-client-secret"
            }));

        builder.ConfigureServices(services =>
        {
            services.AddAuthentication()
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(
                    TestAuthHandler.SchemeName, _ => { });

            services.PostConfigure<AuthenticationOptions>(o =>
            {
                o.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
                o.DefaultSignInScheme = TestAuthHandler.SchemeName;
            });
        });
    }
}
