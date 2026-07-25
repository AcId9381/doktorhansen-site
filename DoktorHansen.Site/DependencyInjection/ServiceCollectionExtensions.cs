using DoktorHansen.Site.Authentication;
using DoktorHansen.Site.Navigation;
using DoktorHansen.Site.Services.Ui;

namespace DoktorHansen.Site.DependencyInjection;

/// <summary>
/// Entry point for wiring the site's services.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// One-stop registration for site services: authentication, authorization, UI helpers, and Swagger.
    /// </summary>
    /// <param name="services">The DI container.</param>
    /// <param name="config">App configuration.</param>
    /// <param name="environment">Current hosting environment.</param>
    /// <returns>The same <see cref="IServiceCollection"/> for chaining.</returns>
    /// <remarks>
    /// Delegates to <see cref="AuthenticationExtensions.AddAppAuthentication"/> and
    /// <see cref="SwaggerExtensions.AddSwaggerWithXmlDocs"/> to keep <c>Program.cs</c> minimal.
    /// </remarks>
    public static IServiceCollection AddSiteServices(
        this IServiceCollection services,
        IConfiguration config,
        IWebHostEnvironment environment)
    {
        services
            .AddAppAuthentication(config, environment)
            .AddAuthorization(options =>
            {
                // App-side role granted from the OIDC allowlist (see
                // RoleAllowlistClaimsTransformation). Use on routes that must be
                // limited to administrators: [Authorize(Policy = "Admin")].
                options.AddPolicy(AppRoles.Admin, policy => policy.RequireRole(AppRoles.Admin));
            });

        // UI helper(s)
        services.AddScoped<IPromptInfoProvider, PromptInfoProvider>();

        // Navigation: the page registry (single source of truth) and the
        // role-aware filter behind the header nav menu. Both are stateless.
        services.AddSingleton<IPageRegistry, PageRegistry>();
        services.AddSingleton<INavigationService, NavigationService>();

        // Swagger/OpenAPI
        services.AddSwaggerWithXmlDocs(environment);

        return services;
    }
}