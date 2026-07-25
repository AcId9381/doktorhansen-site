using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Options;

namespace DoktorHansen.WebInfra;

/// <summary>
/// A reusable and environment-agnostic <see cref="ProblemDetailsFactory"/> implementation
/// that enriches all generated <see cref="ProblemDetails"/> and <see cref="ValidationProblemDetails"/>
/// with consistent diagnostic metadata such as trace ID, timestamp, request path, and query string.
/// </summary>
/// <remarks>
/// <para>
/// This class wraps the default ASP.NET Core <see cref="DefaultProblemDetailsFactory"/>
/// and transparently decorates its output with additional metadata.
/// </para>
///
/// <para>
/// The goal is to provide a uniform error payload shape across all parts of the application
/// — including controller-generated responses, middleware exceptions, and validation errors —
/// without changing application code or adding filters per controller.
/// </para>
///
/// <para><b>Added Metadata:</b></para>
/// <list type="bullet">
///   <item><description><c>traceId</c> — The unique request trace identifier (<see cref="HttpContext.TraceIdentifier"/>).</description></item>
///   <item><description><c>timestamp</c> — UTC timestamp from the injected <see cref="TimeProvider"/>.</description></item>
///   <item><description><c>path</c> — The requested URL path.</description></item>
///   <item><description><c>query</c> — The full query string (if present).</description></item>
/// </list>
///
/// <para>
/// The <c>timestamp</c> field is especially useful in distributed systems where clock drift
/// or multi-node correlation may occur, while <c>traceId</c> provides a direct correlation
/// key to logs and tracing systems.
/// </para>
///
/// <para>
/// This factory can be registered globally via:
/// <code><![CDATA[
/// services.Replace(ServiceDescriptor.Singleton<ProblemDetailsFactory, StandardProblemDetailsFactory>());
/// ]]></code>
/// or using a convenience method such as <c>AddStandardProblemDetailsFactory()</c>.
/// </para>
/// </remarks>
/// <example>
/// Typical usage inside <c>Program.cs</c> or DI setup:
/// <code><![CDATA[
/// builder.Services
///     .AddControllers()
///     .AddStandardProblemDetailsFactory(); // replaces the default
/// ]]></code>
///
/// Example response payload:
/// <code language="json">
/// {
///   "type": "https://tools.ietf.org/html/rfc7231#section-6.5.4",
///   "title": "Not Found",
///   "status": 404,
///   "traceId": "00-1d2e3f4a5b6c7d8e9f0a1b2c3d4e5f6a-1122334455667788-00",
///   "timestamp": "2025-10-05T10:45:12.345Z",
///   "path": "/api/test/404",
///   "query": "?foo=bar"
/// }
/// </code>
/// </example>
public sealed class StandardProblemDetailsFactory(
    IOptions<ApiBehaviorOptions> apiBehaviorOptions,
    IOptions<ProblemDetailsOptions> problemDetailsOptions,
    TimeProvider timeProvider)
    : ProblemDetailsFactory
{
    private readonly ProblemDetailsFactory _inner = new DefaultProblemDetailsFactory(apiBehaviorOptions, problemDetailsOptions);

    /// <inheritdoc />
    public override ProblemDetails CreateProblemDetails(
        HttpContext httpContext,
        int? statusCode = null,
        string? title = null,
        string? type = null,
        string? detail = null,
        string? instance = null)
    {
        var problemDetails = _inner.CreateProblemDetails(httpContext, statusCode, title, type, detail, instance);
        Enrich(problemDetails, httpContext);
        return problemDetails;
    }

    /// <inheritdoc />
    public override ValidationProblemDetails CreateValidationProblemDetails(
        HttpContext httpContext,
        ModelStateDictionary modelStateDictionary,
        int? statusCode = null,
        string? title = null,
        string? type = null,
        string? detail = null,
        string? instance = null)
    {
        var validationProblemDetails = _inner.CreateValidationProblemDetails(
            httpContext, modelStateDictionary, statusCode, title, type, detail, instance);

        Enrich(validationProblemDetails, httpContext);
        return validationProblemDetails;
    }

    /// <summary>
    /// Adds standardized metadata to the provided <see cref="ProblemDetails"/> object.
    /// </summary>
    /// <param name="problemDetails">The <see cref="ProblemDetails"/> to enrich.</param>
    /// <param name="ctx">The current <see cref="HttpContext"/> providing request context.</param>
    /// <remarks>
    /// <para>
    /// Enrichment adds fields like <c>traceId</c>, <c>timestamp</c>, <c>path</c>, and (if applicable) <c>query</c>.
    /// If any field already exists in <see cref="ProblemDetails.Extensions"/>, it will not be overwritten.
    /// </para>
    /// </remarks>
    private void Enrich(ProblemDetails problemDetails, HttpContext ctx)
    {
        problemDetails.Extensions.TryAdd("traceId", ctx.TraceIdentifier);
        problemDetails.Extensions.TryAdd("timestamp", timeProvider.GetUtcNow().UtcDateTime);
        problemDetails.Extensions.TryAdd("path", ctx.Request.Path.Value ?? string.Empty);

        if (ctx.Request.QueryString.HasValue)
        {
            problemDetails.Extensions.TryAdd("query", ctx.Request.QueryString.Value);
        }
    }
}
