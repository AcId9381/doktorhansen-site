using DoktorHansen.Site.Models.Ui;
using System.Security.Claims;

namespace DoktorHansen.Site.Services.Ui;

/// <summary>
/// Default implementation of <see cref="IPromptInfoProvider"/> that
/// computes prompt values based on configuration, environment, and
/// the current HTTP request.
/// </summary>
public sealed class PromptInfoProvider(IConfiguration config, IWebHostEnvironment env)
    : IPromptInfoProvider
{
    /// <inheritdoc />
    public PromptInfo Get(HttpContext ctx)
    {
        // Every deployment sets Ui:PromptHost explicitly (appsettings.Development.json
        // locally, the per-overlay appsettings.Cluster.json in-cluster). These
        // fallbacks only apply when that value is missing, so they mirror the real
        // hosts: local -> localhost, prod -> the public domain.
        var hostLabel = config["Ui:PromptHost"];
        hostLabel ??= env.IsDevelopment() ? "localhost"
            : env.IsStaging() ? "staging"
            : "doktorhansen.dev";

        var user = TryGetUser(ctx.User);
        var rawPath = ctx.Request?.Path.Value ?? "/";
        var displayPath = ToDisplayPath(rawPath);

        return new PromptInfo
        {
            User = user,
            HostLabel = hostLabel,
            Path = displayPath,
            RawPath = rawPath
        };
    }

    /// <summary>
    /// Extracts the effective username from the <see cref="ClaimsPrincipal"/>,
    /// or returns <c>guest</c> if not authenticated.
    /// </summary>
    private static string TryGetUser(ClaimsPrincipal? user)
    {
        var name = (user?.Identity?.IsAuthenticated ?? false) ? user?.Identity?.Name : null;
        return string.IsNullOrWhiteSpace(name) ? "guest" : name.RemoveWhiteSpaces()!;
    }

    /// <summary>
    /// Converts a raw path string into a shorter, display-friendly form
    /// (e.g. <c>/</c> → <c>~</c>, long segments → ellipsized).
    /// </summary>
    private static string ToDisplayPath(string raw)
    {
        if (raw == "/")
        {
            return "~";
        }

        var segments = raw.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        return segments.Length <= 2
            ? "/" + string.Join('/', segments.Select(s => Ellipsize(s, 24)))
            : "/.../" + Ellipsize(segments[^1], 24);
    }

    /// <summary>
    /// Ellipsizes a string to a maximum length by keeping
    /// characters from both ends with "..." in the middle.
    /// </summary>
    private static string Ellipsize(string s, int max)
    {
        if (string.IsNullOrEmpty(s) || s.Length <= max)
        {
            return s;
        }

        var left = (max - 3) / 2;
        var right = max - 3 - left;
        return s[..left] + "..." + s[^right..];
    }
}
