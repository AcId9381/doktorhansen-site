using DoktorHansen.Site.Models;
using DoktorHansen.WebInfra;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace DoktorHansen.Site.Controllers;

/// <summary>
/// Handles application error pages and (in Development) exposes small test endpoints for simulating error conditions.
/// </summary>
/// <remarks>
/// <para>
/// This controller serves the user-facing error pages (e.g., <c>/error</c>, <c>/error/404</c>).
/// It also contains several <see cref="DevelopmentOnlyAttribute"/> endpoints for local testing.
/// Outside of Development, dev-only endpoints return <c>404 Not Found</c>.
/// </para>
///
/// <para><b>Common results:</b></para>
/// <list type="bullet">
///   <item><description><see cref="StatusCodes.Status200OK"/> — Renders an error (or forbidden/not-found) view</description></item>
///   <item><description><see cref="StatusCodes.Status401Unauthorized"/> — Unauthorized test endpoint</description></item>
///   <item><description><see cref="StatusCodes.Status403Forbidden"/> — Forbidden test endpoint</description></item>
///   <item><description><see cref="StatusCodes.Status404NotFound"/> — Not found test/page; also returned for all dev-only endpoints outside Development</description></item>
///   <item><description><see cref="StatusCodes.Status500InternalServerError"/> — Unhandled exception or explicit throw in test endpoint</description></item>
/// </list>
/// </remarks>
[Route("error")]
public class ErrorController(
    ILogger<ErrorController> logger,
    IWebHostEnvironment environment,
    IHttpContextAccessor httpContext
) : Controller
{
    /// <summary>
    /// Handles unhandled exceptions (<c>500</c>).
    /// </summary>
    /// <remarks>
    /// Uses <see cref="IExceptionHandlerPathFeature"/> (populated by <c>UseExceptionHandler</c>) to log details,
    /// then renders the <c>Error</c> view with a populated <see cref="ErrorViewModel"/>.
    ///
    /// <para><b>Responses:</b></para>
    /// <list type="bullet">
    ///   <item><description><see cref="StatusCodes.Status200OK"/> — Error view rendered</description></item>
    ///   <item><description><see cref="StatusCodes.Status500InternalServerError"/> — Underlying cause that routed here</description></item>
    /// </list>
    /// </remarks>
    /// <returns><c>Error</c> view with an <see cref="ErrorViewModel"/>.</returns>
    /// <response code="200">200 OK — Error view rendered.</response>
    /// <response code="500">500 Internal Server Error — Underlying exception that triggered the error pipeline.</response>
    [HttpGet("")]
    public IActionResult Error()
    {
        var exceptionFeature = httpContext.HttpContext?.Features.Get<IExceptionHandlerPathFeature>();

        if (exceptionFeature?.Error is not null)
        {
            logger.LogError(
                exceptionFeature.Error,
                "Unhandled exception at {Path}{Query}",
                exceptionFeature.Path,
                httpContext.HttpContext?.Request.QueryString.Value
            );
        }

        if (WantsProblemJson(httpContext.HttpContext?.Request))
        {
            var ex = exceptionFeature?.Error;
            var isDev = environment.IsDevelopment();

            var problem = new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = isDev ? (ex?.GetType().Name ?? "Unhandled exception") : "Internal Server Error"
            };

            if (isDev && ex is not null)
            {
                problem.Extensions["exception"] = new
                {
                    type = ex.GetType().FullName,
                    message = ex.Message,
                    stack = ex.StackTrace
                };
            }

            return new ObjectResult(problem)
            {
                StatusCode = StatusCodes.Status500InternalServerError,
                ContentTypes = { "application/problem+json" }
            };
        }

        var model = BuildErrorModel(
            statusCode: 500,
            path: exceptionFeature?.Path,
            query: httpContext.HttpContext?.Request.QueryString.Value,
            exception: exceptionFeature?.Error
        );

        return View("Error", model);
    }

    /// <summary>
    /// Handles status-code-specific errors (e.g., <c>401</c>, <c>403</c>, <c>404</c>).
    /// </summary>
    /// <remarks>
    /// Uses <see cref="IStatusCodeReExecuteFeature"/> (populated by <c>UseStatusCodePagesWithReExecute</c> or similar)
    /// to log and render an appropriate view (<c>Forbidden</c>, <c>NotFound</c>, or <c>Error</c>).
    ///
    /// <para><b>Responses:</b></para>
    /// <list type="bullet">
    ///   <item><description><see cref="StatusCodes.Status200OK"/> — Renders a view for the supplied status code</description></item>
    ///   <item><description><see cref="StatusCodes.Status401Unauthorized"/> — Unauthorized (mapped to <c>Forbidden</c> view)</description></item>
    ///   <item><description><see cref="StatusCodes.Status403Forbidden"/> — Forbidden (mapped to <c>Forbidden</c> view)</description></item>
    ///   <item><description><see cref="StatusCodes.Status404NotFound"/> — Not Found (mapped to <c>NotFound</c> view)</description></item>
    /// </list>
    /// </remarks>
    /// <param name="statusCode">The HTTP status code to render.</param>
    /// <returns>The corresponding error view with an <see cref="ErrorViewModel"/>.</returns>
    /// <response code="200">200 OK — Error view rendered for the provided status code.</response>
    /// <response code="401">401 Unauthorized — Routed here and rendered as a Forbidden view.</response>
    /// <response code="403">403 Forbidden — Rendered as a Forbidden view.</response>
    /// <response code="404">404 Not Found — Rendered as a NotFound view.</response>
    [HttpGet("{statusCode:int}")]
    public IActionResult HttpStatusError(int statusCode)
    {
        var feature = httpContext.HttpContext?.Features.Get<IStatusCodeReExecuteFeature>();

        logger.LogWarning(
            "HTTP {StatusCode} at {Path}{Query}",
            statusCode,
            feature?.OriginalPath,
            feature?.OriginalQueryString
        );

        if (WantsProblemJson(httpContext.HttpContext?.Request))
        {
            var title = statusCode switch
            {
                401 => "Unauthorized",
                403 => "Forbidden",
                404 => "Not Found",
                _ => "Error"
            };

            var detail = statusCode == 404 ? "The requested page was not found." : null;

            var problem = new ProblemDetails
            {
                Status = statusCode,
                Title = title,
                Detail = detail
            };

            return new ObjectResult(problem)
            {
                StatusCode = statusCode,
                ContentTypes = { "application/problem+json" }
            };
        }

        var model = BuildErrorModel(
            statusCode: statusCode,
            path: feature?.OriginalPath,
            query: feature?.OriginalQueryString
        );

        return statusCode switch
        {
            401 => View("Forbidden", model),
            403 => View("Forbidden", model),
            404 => View("NotFound", model),
            _ => View("Error", model)
        };
    }

    /// <summary>
    /// Decides whether the caller prefers an RFC7807 <c>application/problem+json</c>
    /// response over an HTML error view, based on the request's <c>Accept</c>,
    /// <c>X-Requested-With</c>, or <c>Content-Type</c> headers.
    /// </summary>
    private static bool WantsProblemJson(HttpRequest? request)
    {
        if (request is null)
        {
            return false;
        }

        var accept = request.Headers.Accept.ToString();
        if (!string.IsNullOrWhiteSpace(accept))
        {
            if (accept.Contains("application/problem+json", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (accept.Contains("application/json", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        if (string.Equals(request.Headers.XRequestedWith, "XMLHttpRequest", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var contentType = request.ContentType;
        return !string.IsNullOrWhiteSpace(contentType)
               && contentType.Contains("application/json", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// <b>Development-only.</b> Tests <see cref="AuthorizeAttribute"/> (requires a signed-in user).
    /// </summary>
    /// <remarks>
    /// Returns <c>200 OK</c> with <c>text/plain</c> when authenticated.
    /// If unauthenticated, your cookie auth may <b>redirect</b> to the login page (since this is not under <c>/api/*</c>).
    /// Outside Development, this endpoint returns <c>404 Not Found</c>.
    ///
    /// <para><b>Responses:</b></para>
    /// <list type="bullet">
    ///   <item><description><see cref="StatusCodes.Status200OK"/> — Signed in</description></item>
    ///   <item><description>302 — Redirect to login (typical when unauthenticated on non-API routes)</description></item>
    ///   <item><description><see cref="StatusCodes.Status404NotFound"/> — Outside Development</description></item>
    /// </list>
    /// </remarks>
    /// <returns><c>text/plain</c> confirming the user is authorized.</returns>
    /// <response code="200">200 OK — Authorized.</response>
    /// <response code="302">302 Found — Redirect to login when unauthenticated.</response>
    /// <response code="404">404 Not Found — Outside Development.</response>
    [HttpGet("test/auth")]
    [Authorize]
    [DevelopmentOnly]
    [ApiExplorerSettings(GroupName = "Test")]
    public IActionResult TestAuthorize()
    {
        return Content("Authorized - you are signed in.", "text/plain");
    }

    /// <summary>
    /// <b>Development-only.</b> Always returns <c>401 Unauthorized</c>.
    /// </summary>
    /// <remarks>
    /// Useful for verifying how your app surfaces unauthorized errors.
    /// Outside Development, this endpoint returns <c>404 Not Found</c>.
    ///
    /// <para><b>Responses:</b></para>
    /// <list type="bullet">
    ///   <item><description><see cref="StatusCodes.Status401Unauthorized"/> — Always in Development</description></item>
    ///   <item><description><see cref="StatusCodes.Status404NotFound"/> — Outside Development</description></item>
    /// </list>
    /// </remarks>
    /// <returns>An <see cref="UnauthorizedResult"/>.</returns>
    /// <response code="401">401 Unauthorized — Always returned in Development.</response>
    /// <response code="404">404 Not Found — Outside Development.</response>
    [HttpGet("test/401")]
    [AllowAnonymous]
    [DevelopmentOnly]
    [ApiExplorerSettings(GroupName = "Test")]
    public IActionResult UnauthorizedTest() => Unauthorized();

    /// <summary>
    /// <b>Development-only.</b> Requires the <c>MasterOfUniverse</c> role.
    /// </summary>
    /// <remarks>
    /// Typically results in <c>403 Forbidden</c> for dev users who lack the role.
    /// Outside Development, this endpoint returns <c>404 Not Found</c>.
    ///
    /// <para><b>Responses:</b></para>
    /// <list type="bullet">
    ///   <item><description><see cref="StatusCodes.Status200OK"/> — If the user has the required role</description></item>
    ///   <item><description><see cref="StatusCodes.Status403Forbidden"/> — Authenticated but lacking the role</description></item>
    ///   <item><description><see cref="StatusCodes.Status404NotFound"/> — Outside Development</description></item>
    /// </list>
    /// </remarks>
    /// <returns><c>200 OK</c> plain text when authorized; otherwise <c>403 Forbidden</c>.</returns>
    /// <response code="200">200 OK — Authorized (role present).</response>
    /// <response code="403">403 Forbidden — Authenticated but role missing.</response>
    /// <response code="404">404 Not Found — Outside Development.</response>
    [HttpGet("test/403")]
    [Authorize(Roles = "MasterOfUniverse")]
    [DevelopmentOnly]
    [ApiExplorerSettings(GroupName = "Test")]
    public IActionResult TestForbidden()
    {
        return Ok("You should not see this if you aren't MasterOfUniverse.");
    }

    /// <summary>
    /// <b>Development-only.</b> Throws an exception to test the 500 error pipeline.
    /// </summary>
    /// <remarks>
    /// Intended to verify global exception handling and the rendered 500 Error view.
    /// Outside Development, this endpoint returns <c>404 Not Found</c>.
    ///
    /// <para><b>Responses:</b></para>
    /// <list type="bullet">
    ///   <item><description><see cref="StatusCodes.Status500InternalServerError"/> — Always in Development due to thrown exception</description></item>
    ///   <item><description><see cref="StatusCodes.Status404NotFound"/> — Outside Development</description></item>
    /// </list>
    /// </remarks>
    /// <returns>Never returns; always throws.</returns>
    /// <response code="500">500 Internal Server Error — Always in Development due to thrown exception.</response>
    /// <response code="404">404 Not Found — Outside Development.</response>
    [HttpGet("test/500")]
    [DevelopmentOnly]
    [ApiExplorerSettings(GroupName = "Test")]
    public IActionResult TestException()
    {
        throw new Exception("Test");
    }

    /// <summary>
    /// Builds an <see cref="ErrorViewModel"/> from the given context.
    /// </summary>
    /// <param name="statusCode">The HTTP status code.</param>
    /// <param name="path">The request path that caused the error.</param>
    /// <param name="query">The query string, if any.</param>
    /// <param name="exception">The exception, if available.</param>
    /// <returns>A populated <see cref="ErrorViewModel"/> for rendering error views.</returns>
    private ErrorViewModel BuildErrorModel(
        int? statusCode,
        string? path,
        string? query,
        Exception? exception = null
    ) =>
        new()
        {
            StatusCode = statusCode,
            RequestPath = path,
            QueryString = query,
            ExceptionMessage = exception?.Message,
            StackTrace = exception?.StackTrace,
            ShowDetails = environment.IsDevelopment(),
            TraceId = httpContext.HttpContext?.TraceIdentifier
        };
}
