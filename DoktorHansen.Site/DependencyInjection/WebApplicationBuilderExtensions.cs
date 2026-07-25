using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Configuration.Json;

namespace DoktorHansen.Site.DependencyInjection;

public static class WebApplicationBuilderExtensions
{
    /// <summary>
    /// One-stop registration for the site. Wires presentation + app services + health monitoring.
    /// </summary>
    public static WebApplicationBuilder AddSiteServices(this WebApplicationBuilder builder)
    {
        // Cluster-supplied config layer. Only the k8s deployments provide this
        // file (mounted from a per-overlay ConfigMap at /app/appsettings.Cluster.json);
        // it is absent for local development. It is layered immediately after
        // appsettings.{Environment}.json so cluster-only settings override the
        // shared defaults while environment variables still win over everything.
        // Keeping ASPNETCORE_ENVIRONMENT=Development on the dev cluster (so the
        // [DevelopmentOnly] endpoints stay on) no longer forces per-instance
        // env-var overrides in the overlay — cluster-only settings live here.
        builder.AddClusterConfiguration();

        // Presentation layer (MVC/Razor + ProblemDetails, etc.)
        builder.Services.AddPresentation(builder.Environment);

        // App / core services
        builder.Services.AddSiteServices(builder.Configuration, builder.Environment);

        // Health checks registration
        builder.Services.AddHealthMonitoring(builder.Configuration);

        return builder;
    }

    /// <summary>
    /// Adds the optional cluster-supplied <c>appsettings.Cluster.json</c> source,
    /// inserted directly after <c>appsettings.{Environment}.json</c> so it overrides
    /// the shared defaults but is still overridden by environment variables. The
    /// file is absent locally (<c>optional: true</c>) and supplied only in-cluster.
    /// </summary>
    private static void AddClusterConfiguration(this WebApplicationBuilder builder)
    {
        // ConfigurationManager exposes its source list through IConfigurationBuilder.
        // Mutating it re-materialises every provider in order, so inserting keeps the
        // intended precedence (later sources win).
        IList<IConfigurationSource> sources = ((IConfigurationBuilder)builder.Configuration).Sources;

        // Position just after the last appsettings*.json source so it layers on top
        // of appsettings.json and appsettings.{Environment}.json, but ahead of the
        // environment-variable and command-line sources (which still override it).
        var insertAt = sources.Count;
        for (var i = sources.Count - 1; i >= 0; i--)
        {
            if (sources[i] is JsonConfigurationSource { Path: { } path }
                && path.StartsWith("appsettings", StringComparison.OrdinalIgnoreCase))
            {
                insertAt = i + 1;
                break;
            }
        }

        var clusterSource = new JsonConfigurationSource
        {
            Path = "appsettings.Cluster.json",
            Optional = true,
            ReloadOnChange = true
        };
        // Resolve the file provider against the content root, mirroring how the
        // built-in AddJsonFile(...) wires up the appsettings.*.json sources.
        clusterSource.ResolveFileProvider();

        sources.Insert(insertAt, clusterSource);
    }
}