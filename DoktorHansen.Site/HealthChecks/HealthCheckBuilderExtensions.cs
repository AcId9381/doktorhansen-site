using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace DoktorHansen.Site.HealthChecks;

public static class HealthCheckBuilderExtensions
{
    /// <summary>
    /// Adds a TCP connectivity health check to the health check pipeline.
    /// </summary>
    public static IHealthChecksBuilder AddTcpHealthCheck(
        this IHealthChecksBuilder builder,
        string host,
        int port,
        TimeSpan? timeout = null,
        string? name = null,
        HealthStatus failureStatus = HealthStatus.Unhealthy,
        IEnumerable<string>? tags = null)
    {
        var effectiveTimeout = timeout ?? TimeSpan.FromSeconds(3);

        return builder.AddTypeActivatedCheck<TcpHealthCheck>(
            name: name ?? $"tcp:{host}:{port}",
            failureStatus: failureStatus,
            tags: tags ?? ["ready"],
            timeout: effectiveTimeout,
            args: [host, port, effectiveTimeout]
        );
    }
}