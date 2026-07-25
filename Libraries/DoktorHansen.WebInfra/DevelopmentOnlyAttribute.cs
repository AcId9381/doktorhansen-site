using Microsoft.AspNetCore.Authorization;

namespace DoktorHansen.WebInfra;

/// <summary>
/// Marker attribute that indicates a controller or action
/// should only be available when the application is running
/// in the <c>Development</c> environment.
/// </summary>
/// <remarks>
/// <para>
/// This attribute itself does not enforce the restriction.
/// Instead, <see cref="DevelopmentOnlyMiddlewareExtensions.UseDevelopmentOnlyEndpoints"/>
/// inspects endpoint metadata at runtime and short-circuits requests to these endpoints
/// with a <c>404 Not Found</c> response when the environment is not Development.
/// </para>
///
/// <para>
/// Typical usage is to annotate diagnostic, test, or experimental endpoints
/// that should never be exposed in staging or production environments.
/// </para>
///
/// <para>
/// Because enforcement happens in middleware before authentication and authorization,
/// requests to endpoints marked with <see cref="DevelopmentOnlyAttribute"/> are hidden
/// from clients in non-Development environments (no redirects, no 401/403 challenges).
/// </para>
///
/// <para><b>Security Considerations:</b></para>
/// <list type="bullet">
///   <item><description>
///   This attribute is not a replacement for <see cref="AuthorizeAttribute"/>.
///   Always apply proper authentication/authorization where appropriate.
///   </description></item>
///   <item><description>
///   The attribute ensures visibility of endpoints is restricted by environment,
///   but once inside Development, normal authorization rules still apply.
///   </description></item>
///   <item><description>
///   Never use <see cref="DevelopmentOnlyAttribute"/> as the sole guard
///   for sensitive or privileged functionality.
///   </description></item>
/// </list>
/// </remarks>
/// <example>
/// Apply to a single action:
/// <code>
/// public class UsersController : Controller
/// {
///     [HttpGet("api/users/debug-info")]
///     [DevelopmentOnly]
///     public IActionResult DebugInfo() => Ok(new { UserCount = 42 });
/// }
/// </code>
/// </example>
/// <example>
/// Apply to an entire controller:
/// <code>
/// [ApiController]
/// [Route("api/test")]
/// [DevelopmentOnly]
/// public class TestController : ControllerBase
/// {
///     [HttpGet("ping")]
///     public IActionResult Ping() => Ok("pong");
/// }
/// </code>
/// </example>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, Inherited = true, AllowMultiple = false)]
public sealed class DevelopmentOnlyAttribute : Attribute
{
}
