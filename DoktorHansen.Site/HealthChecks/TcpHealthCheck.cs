using System.Net.Sockets;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace DoktorHansen.Site.HealthChecks;

/// <summary>
/// A health check that tries to open a TCP connection to a host/port
/// within a specified timeout.
/// </summary>
public sealed class TcpHealthCheck(string host, int port, TimeSpan timeout) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var client = new TcpClient();
            var connectTask = client.ConnectAsync(host, port);
            var completed = await Task.WhenAny(connectTask, Task.Delay(timeout, cancellationToken));

            if (completed != connectTask)
            {
                return HealthCheckResult.Unhealthy($"TCP connect to {host}:{port} timed out after {timeout.TotalSeconds} sec.");
            }

            return client.Connected
                ? HealthCheckResult.Healthy($"TCP connection to {host}:{port} succeeded.")
                : HealthCheckResult.Unhealthy($"TCP connection to {host}:{port} failed.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy($"TCP connection to {host}:{port} threw an exception.", ex);
        }
    }
}
