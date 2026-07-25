using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace DoktorHansen.WebInfra;

/// <summary>
/// Provides middleware to enforce <see cref="DevelopmentOnlyAttribute"/>
/// endpoint restrictions.
/// </summary>
/// <remarks>
/// <para>
/// This middleware inspects the selected <see cref="Endpoint"/> after routing
/// but before authentication/authorization. If the endpoint is annotated with
/// <see cref="DevelopmentOnlyAttribute"/> and the current <see cref="IWebHostEnvironment"/>
/// is not Development, the request is short-circuited with a <c>404 Not Found</c>.
/// </para>
///
/// <para>
/// This ensures that dev-only endpoints are effectively hidden outside Development,
/// avoiding unwanted 302 redirects to login pages or 401/403 responses that could
/// reveal their existence.
/// </para>
///
/// <para><b>Security Considerations:</b></para>
/// <list type="bullet">
///   <item><description>
///   This middleware is designed to complement — not replace — authentication
///   and authorization. Sensitive features should still be protected
///   by <see cref="Microsoft.AspNetCore.Authorization.AuthorizeAttribute"/>.
///   </description></item>
///   <item><description>
///   In Development, all annotated endpoints are available, so developers must
///   still apply appropriate security (e.g. roles, policies) if needed.
///   </description></item>
///   <item><description>
///   Use this middleware only for diagnostics, test endpoints, and similar cases
///   where hiding functionality in production is the primary goal.
///   </description></item>
/// </list>
/// </remarks>
/// <example>
/// Typical Program.cs configuration:
/// <code>
/// var app = builder.Build();
///
/// app.UseRouting();
/// app.UseDevelopmentOnlyEndpoints(); // must come before authentication
/// app.UseAuthentication();
/// app.UseAuthorization();
///
/// app.MapControllers();
/// </code>
/// </example>
public static class DevelopmentOnlyMiddlewareExtensions
{
    /// <summary>
    /// Adds middleware that hides endpoints marked with <see cref="DevelopmentOnlyAttribute"/>
    /// when the hosting environment is not Development.
    /// </summary>
    /// <param name="app">The application pipeline builder.</param>
    /// <returns>The same <see cref="IApplicationBuilder"/> instance, for chaining.</returns>
    /// <remarks>
    /// In Development, this middleware is effectively inert.
    /// In non-Development environments, requests targeting dev-only endpoints
    /// are terminated early with <c>404 Not Found</c>.
    /// </remarks>
    public static IApplicationBuilder UseDevelopmentOnlyEndpoints(this IApplicationBuilder app) =>
        app.Use(async (ctx, next) =>
        {
            var env = ctx.RequestServices.GetRequiredService<IWebHostEnvironment>();

            if (!env.IsDevelopment())
            {
                var endpoint = ctx.GetEndpoint();
                if (endpoint?.Metadata.GetMetadata<DevelopmentOnlyAttribute>() is not null)
                {
                    ctx.Response.StatusCode = StatusCodes.Status404NotFound;
                    return;
                }
            }

            await next();
        });
}
