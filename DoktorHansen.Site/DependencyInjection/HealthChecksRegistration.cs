using DoktorHansen.Site.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace DoktorHansen.Site.DependencyInjection;

public static class HealthChecksRegistration
{
    /// <summary>
    /// Registers health checks (liveness/readiness) and any providers.
    /// </summary>
    public static IServiceCollection AddHealthMonitoring(
        this IServiceCollection services,
        IConfiguration config)
    {
        var healthChecks = services.AddHealthChecks();

        // Liveness (process is up)
        healthChecks.AddCheck("self",
            () => HealthCheckResult.Healthy("App is running"),
            tags: ["live"]);

        // Example: SQL / Postgres / Redis (uncomment after adding provider packages)
        var sql = config.GetConnectionString("DefaultConnection");
        if (!string.IsNullOrWhiteSpace(sql))
        {
            // dotnet add package AspNetCore.HealthChecks.SqlServer
            // hc.AddSqlServer(sql, name: "sqlserver", tags: new[] { "ready" });
        }

        var pg = config.GetConnectionString("Postgres");
        if (!string.IsNullOrWhiteSpace(pg))
        {
            // dotnet add package AspNetCore.HealthChecks.NpgSql
            // hc.AddNpgSql(pg, name: "postgres", tags: new[] { "ready" });
        }

        var redis = config.GetConnectionString("Redis");
        if (!string.IsNullOrWhiteSpace(redis))
        {
            // dotnet add package AspNetCore.HealthChecks.Redis
            // hc.AddRedis(redis, name: "redis", tags: new[] { "ready" });
        }

        // TCP readiness (uses your TcpHealthCheck + helper)
        var host = config["Health:Tcp:Host"];
        var portStr = config["Health:Tcp:Port"];
        if (!string.IsNullOrWhiteSpace(host) && int.TryParse(portStr, out var port))
        {
            healthChecks.AddTcpHealthCheck(host!, port, TimeSpan.FromSeconds(3));
        }

        return services;
    }
}
