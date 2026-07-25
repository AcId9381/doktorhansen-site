using DoktorHansen.WebInfra;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoktorHansen.Site.Controllers;

/// <summary>
/// Provides development-only endpoints for simulating common HTTP responses.
/// </summary>
/// <remarks>
/// <para>
/// This controller is decorated with <see cref="DevelopmentOnlyAttribute"/>.
/// In non-development environments, all actions will return <c>404 Not Found</c>
/// and will be effectively hidden from the API surface.
/// </para>
/// <para>
/// Intended for verifying middleware behavior, API client error handling, authentication,
/// and authorization flows during development.
/// </para>
///
/// <para><b>Possible responses across all endpoints:</b></para>
/// <list type="bullet">
///   <item><description><see cref="StatusCodes.Status200OK"/> — Success (e.g., authenticated check or authorized access)</description></item>
///   <item><description><see cref="StatusCodes.Status401Unauthorized"/> — Unauthorized (not authenticated)</description></item>
///   <item><description><see cref="StatusCodes.Status403Forbidden"/> — Forbidden (authenticated but not authorized)</description></item>
///   <item><description><see cref="StatusCodes.Status404NotFound"/> — Always returned outside Development (hides endpoints)</description></item>
///   <item><description><see cref="StatusCodes.Status500InternalServerError"/> — Internal Server Error (intentional unhandled exception)</description></item>
/// </list>
/// </remarks>
[ApiController]
[Route("api/test")]
[DevelopmentOnly]
[ApiExplorerSettings(GroupName = "Test")]
public class TestApiController : ControllerBase
{
    /// <summary>
    /// Returns <c>200 OK</c> if the caller is authenticated.
    /// </summary>
    /// <remarks>
    /// Useful for sanity-checking authentication setup.
    /// Outside of Development this endpoint always returns <c>404 Not Found</c>.
    ///
    /// <para><b>Responses:</b></para>
    /// <list type="bullet">
    ///   <item><description><see cref="StatusCodes.Status200OK"/> — Authenticated; returns identity info</description></item>
    ///   <item><description><see cref="StatusCodes.Status401Unauthorized"/> — Not authenticated</description></item>
    ///   <item><description><see cref="StatusCodes.Status404NotFound"/> — Outside Development (hidden by <see cref="DevelopmentOnlyAttribute"/>)</description></item>
    /// </list>
    /// </remarks>
    /// <returns>A JSON object with <c>ok=true</c> and the authenticated user name.</returns>
    /// <response code="200">200 OK — The user is authenticated; returns identity information.</response>
    /// <response code="401">401 Unauthorized — The request is not authenticated.</response>
    /// <response code="404">404 Not Found — Always returned outside Development.</response>
    [HttpGet("auth-only")]
    [Authorize]
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult AuthOnly() => Ok(new { ok = true, user = User.Identity?.Name });

    /// <summary>
    /// Always returns <c>401 Unauthorized</c> without redirect.
    /// </summary>
    /// <remarks>
    /// Demonstrates how API routes return status codes instead of HTML redirects.
    /// Outside of Development this endpoint always returns <c>404 Not Found</c>.
    ///
    /// <para><b>Responses:</b></para>
    /// <list type="bullet">
    ///   <item><description><see cref="StatusCodes.Status401Unauthorized"/> — Always returned in Development</description></item>
    ///   <item><description><see cref="StatusCodes.Status404NotFound"/> — Outside Development</description></item>
    /// </list>
    /// </remarks>
    /// <returns>An <c>UnauthorizedResult</c>.</returns>
    /// <response code="401">401 Unauthorized — Always returned in Development.</response>
    /// <response code="404">404 Not Found — Always returned outside Development.</response>
    [HttpGet("401")]
    [AllowAnonymous]
    [Produces("application/problem+json")]
    public IActionResult UnauthorizedTest() => Unauthorized();

    /// <summary>
    /// Requires the <c>MasterOfUniverse</c> role; otherwise returns <c>403 Forbidden</c>.
    /// </summary>
    /// <remarks>
    /// Intended for testing role-based authorization.
    /// Outside of Development this endpoint always returns <c>404 Not Found</c>.
    ///
    /// <para><b>Responses:</b></para>
    /// <list type="bullet">
    ///   <item><description><see cref="StatusCodes.Status200OK"/> — Caller has the <c>MasterOfUniverse</c> role</description></item>
    ///   <item><description><see cref="StatusCodes.Status403Forbidden"/> — Authenticated but not authorized</description></item>
    ///   <item><description><see cref="StatusCodes.Status404NotFound"/> — Outside Development</description></item>
    /// </list>
    /// </remarks>
    /// <returns><c>200 OK</c> with JSON if authorized; otherwise <c>403 Forbidden</c>.</returns>
    /// <response code="200">200 OK — The caller has the <c>MasterOfUniverse</c> role.</response>
    /// <response code="403">403 Forbidden — The caller is authenticated but not authorized.</response>
    /// <response code="404">404 Not Found — Always returned outside Development.</response>
    [HttpGet("403")]
    [Authorize(Roles = "MasterOfUniverse")]
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult ForbiddenTest() => Ok(new { shouldNotSee = true });

    /// <summary>
    /// Requires the <c>Admin</c> authorization policy; otherwise returns <c>403 Forbidden</c>.
    /// </summary>
    /// <remarks>
    /// Exercises the app-side <c>Admin</c> policy (role granted from the OIDC
    /// allowlist). Outside of Development this endpoint always returns <c>404 Not Found</c>.
    ///
    /// <para><b>Responses:</b></para>
    /// <list type="bullet">
    ///   <item><description><see cref="StatusCodes.Status200OK"/> — Caller satisfies the <c>Admin</c> policy</description></item>
    ///   <item><description><see cref="StatusCodes.Status401Unauthorized"/> — Not authenticated</description></item>
    ///   <item><description><see cref="StatusCodes.Status403Forbidden"/> — Authenticated but not an admin</description></item>
    ///   <item><description><see cref="StatusCodes.Status404NotFound"/> — Outside Development</description></item>
    /// </list>
    /// </remarks>
    /// <returns><c>200 OK</c> with JSON if authorized; otherwise <c>401</c>/<c>403</c>.</returns>
    /// <response code="200">200 OK — The caller satisfies the <c>Admin</c> policy.</response>
    /// <response code="401">401 Unauthorized — The request is not authenticated.</response>
    /// <response code="403">403 Forbidden — The caller is authenticated but not an admin.</response>
    /// <response code="404">404 Not Found — Always returned outside Development.</response>
    [HttpGet("admin-only")]
    [Authorize(Policy = "Admin")]
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult AdminOnly() => Ok(new { ok = true, user = User.Identity?.Name });

    /// <summary>
    /// Returns <c>404 Not Found</c> with an RFC 7807 <see cref="ProblemDetails"/> body.
    /// </summary>
    /// <remarks>
    /// Useful for testing how clients parse RFC 7807 problem details.
    /// Outside of Development this endpoint always returns <c>404 Not Found</c> before reaching this action.
    ///
    /// <para><b>Responses:</b></para>
    /// <list type="bullet">
    ///   <item><description><see cref="StatusCodes.Status404NotFound"/> — Always returned (ProblemDetails in Dev, empty outside)</description></item>
    /// </list>
    /// </remarks>
    /// <returns>A <see cref="ProblemDetails"/> with a <c>404</c> status code.</returns>
    /// <response code="404">404 Not Found — Always returned in Development (with body) or outside Development (empty).</response>
    [HttpGet("404")]
    [AllowAnonymous]
    [Produces("application/problem+json")]
    public IActionResult NotFoundTest() =>
        Problem(
            statusCode: 404,
            title: "Not Found",
            detail: "This is a test 404 emitted by the API controller."
        );

    /// <summary>
    /// Throws an unhandled exception → 500 ProblemDetails via middleware.
    /// </summary>
    /// <remarks>
    /// Intended for testing global exception handling (e.g. middleware like
    /// <c>Hellang.Middleware.ProblemDetails</c>).
    /// Outside of Development this endpoint always returns <c>404 Not Found</c>.
    ///
    /// <para><b>Responses:</b></para>
    /// <list type="bullet">
    ///   <item><description><see cref="StatusCodes.Status500InternalServerError"/> — Always returned in Development due to unhandled exception</description></item>
    ///   <item><description><see cref="StatusCodes.Status404NotFound"/> — Outside Development</description></item>
    /// </list>
    /// </remarks>
    /// <returns>Never returns; always throws.</returns>
    /// <response code="500">500 Internal Server Error — Always returned in Development due to the unhandled exception.</response>
    /// <response code="404">404 Not Found — Always returned outside Development.</response>
    [HttpGet("500")]
    [AllowAnonymous]
    [Produces("application/problem+json")]
    public IActionResult Boom() => throw new Exception("Test API 500: Boom 💥");
}
