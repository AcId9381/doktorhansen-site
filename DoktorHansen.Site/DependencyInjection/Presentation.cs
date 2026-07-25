using DoktorHansen.WebInfra;

using Hellang.Middleware.ProblemDetails;

namespace DoktorHansen.Site.DependencyInjection;

/// <summary>
/// Presentation-layer service registrations for the web app.
/// Configures MVC/Razor, runtime compilation (in Development),
/// HTTP context access, and ProblemDetails (Hellang) defaults.
/// </summary>
public static class Presentation
{
    /// <summary>
    /// Adds presentation concerns (controllers, Razor Pages, ProblemDetails)
    /// to the provided <see cref="IServiceCollection"/>.
    /// </summary>
    /// <param name="services">The DI container to register services into.</param>
    /// <param name="env">The current hosting environment.</param>
    /// <returns>
    /// The same <see cref="IServiceCollection"/> instance to enable chaining.
    /// </returns>
    /// <remarks>
    /// This method:
    /// <list type="bullet">
    ///   <item><description>
    ///   Registers MVC controllers with views and Razor Pages; enables
    ///   Razor runtime compilation in <c>Development</c>.
    ///   </description></item>
    ///   <item><description>
    ///   Adds <see cref="IHttpContextAccessor"/> so request context
    ///   can be accessed in services and views.
    ///   </description></item>
    ///   <item><description>
    ///   Configures Hellang ProblemDetails to include exception details
    ///   only in <c>Development</c>, and enriches responses with trace id,
    ///   timestamp, request path and query string (for API and negotiated web responses).
    ///   </description></item>
    /// </list>
    /// </remarks>
    public static IServiceCollection AddPresentation(this IServiceCollection services, IWebHostEnvironment env)
    {
        var isDev = env.IsDevelopment();

        if (isDev)
        {
            services.AddControllersWithViews().AddRazorRuntimeCompilation();
            services.AddRazorPages().AddRazorRuntimeCompilation();
        }
        else
        {
            services.AddControllersWithViews();
            services.AddRazorPages();
        }

        services.AddHttpContextAccessor();

        services.AddProblemDetails(options =>
        {
            options.IncludeExceptionDetails = static (ctx, _) =>
                ctx.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment();

            options.MapToStatusCode<UnauthorizedAccessException>(StatusCodes.Status403Forbidden);
            options.MapToStatusCode<KeyNotFoundException>(StatusCodes.Status404NotFound);
            options.MapToStatusCode<NotImplementedException>(StatusCodes.Status501NotImplemented);

            options.OnBeforeWriteDetails = static (ctx, problem) =>
            {
                if (!problem.Extensions.ContainsKey("traceId"))
                {
                    problem.Extensions["traceId"] = ctx.TraceIdentifier;
                }

                if (!problem.Extensions.ContainsKey("timestamp"))
                {
                    problem.Extensions["timestamp"] = DateTime.UtcNow;
                }

                if (!problem.Extensions.ContainsKey("path"))
                {
                    problem.Extensions["path"] = ctx.Request.Path.Value;
                }

                if (ctx.Request.QueryString.HasValue && !problem.Extensions.ContainsKey("query"))
                {
                    problem.Extensions["query"] = ctx.Request.QueryString.Value;
                }
            };
        });

        services.AddStandardProblemDetailsFactory();

        return services;
    }
}
