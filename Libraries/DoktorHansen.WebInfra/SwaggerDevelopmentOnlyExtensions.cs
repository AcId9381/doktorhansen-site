using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.Extensions.DependencyInjection;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace DoktorHansen.WebInfra;

/// <summary>
/// Provides extension methods for <see cref="SwaggerGenOptions"/> that help
/// ensure test- or development-only endpoints are hidden from Swagger/OpenAPI
/// documentation in non-development environments, and optionally route actions
/// into specific Swagger documents based on <see cref="ApiDescription.GroupName"/>.
/// </summary>
/// <remarks>
/// <para>
/// Endpoints marked with <see cref="DevelopmentOnlyAttribute"/> are useful for
/// diagnostics, testing, or local development workflows. However, they should not
/// be visible in production or staging environments. These extensions let you
/// automatically filter them out of Swagger/OpenAPI documentation outside
/// <c>Development</c>.
/// </para>
/// <para>
/// Additionally, many projects separate their API surface into multiple Swagger
/// documents (e.g., <c>v1</c> for public APIs, <c>Test</c> for diagnostics).
/// The grouping overload provided here makes it easy to send each action into the
/// correct Swagger document according to <see cref="ApiDescription.GroupName"/>.
/// </para>
/// </remarks>
public static class SwaggerDevelopmentOnlyExtensions
{
    /// <summary>
    /// Configures Swagger to automatically exclude endpoints decorated with
    /// <see cref="DevelopmentOnlyAttribute"/> (at either controller or action level)
    /// when the application is not running in the <c>Development</c> environment.
    /// </summary>
    /// <param name="c">
    /// The <see cref="SwaggerGenOptions"/> being configured.
    /// </param>
    /// <param name="env">
    /// The current hosting environment, typically provided by
    /// <see cref="IWebHostEnvironment"/> from the DI container.
    /// </param>
    /// <returns>
    /// The same <see cref="SwaggerGenOptions"/> instance for chaining.
    /// </returns>
    /// <remarks>
    /// <para>
    /// In <c>Development</c>, all endpoints are included in the generated
    /// OpenAPI specification. In any other environment (<c>Production</c>,
    /// <c>Staging</c>, etc.), endpoints annotated with
    /// <see cref="DevelopmentOnlyAttribute"/> are omitted entirely.
    /// </para>
    /// <para>
    /// This ensures diagnostic or test-only APIs are not accidentally exposed
    /// in API documentation for production deployments.
    /// </para>
    /// <para>
    /// Typical usage:
    /// <code><![CDATA[
    /// services.AddSwaggerGen(c =>
    /// {
    ///     c.ExcludeDevelopmentOnlyEndpointsOutsideDev(env);
    ///     c.SwaggerDoc("v1", new OpenApiInfo { Title = "My API", Version = "v1" });
    /// });
    /// ]]></code>
    /// </para>
    /// </remarks>
    public static SwaggerGenOptions ExcludeDevelopmentOnlyEndpointsOutsideDev(
        this SwaggerGenOptions c, IWebHostEnvironment env)
    {
        c.DocInclusionPredicate((docName, apiDesc) =>
        {
            if (env.IsDevelopment())
            {
                return true;
            }

            var hasDevOnly = apiDesc.TryGetMethodInfo(out var mi)
                             && (mi.GetCustomAttributes(true).OfType<DevelopmentOnlyAttribute>().Any()
                                 || mi.DeclaringType?.GetCustomAttributes(true).OfType<DevelopmentOnlyAttribute>()
                                     .Any() == true);

            return !hasDevOnly;
        });

        return c;
    }

    /// <summary>
    /// Configures Swagger to:
    /// <list type="bullet">
    ///   <item>
    ///     <description>
    ///     Exclude endpoints decorated with <see cref="DevelopmentOnlyAttribute"/>
    ///     when the environment is not <c>Development</c>.
    ///     </description>
    ///   </item>
    ///   <item>
    ///     <description>
    ///     Route each API action into a Swagger document based on
    ///     <see cref="ApiDescription.GroupName"/> (falling back to <paramref name="defaultGroup"/>).
    ///     </description>
    ///   </item>
    /// </list>
    /// </summary>
    /// <param name="c">The <see cref="SwaggerGenOptions"/> being configured.</param>
    /// <param name="env">The current hosting environment.</param>
    /// <param name="defaultGroup">
    /// The Swagger document name to use when <see cref="ApiDescription.GroupName"/>
    /// is <c>null</c>. Defaults to <c>"v1"</c>.
    /// </param>
    /// <returns>The same <see cref="SwaggerGenOptions"/> instance for chaining.</returns>
    /// <remarks>
    /// <para>
    /// This overload is useful when you use multiple Swagger documents, e.g.:
    /// </para>
    /// <list type="bullet">
    ///   <item><description><c>"v1"</c> → public APIs</description></item>
    ///   <item><description><c>"Test"</c> → development-only endpoints</description></item>
    /// </list>
    /// <para>
    /// Example usage:
    /// <code><![CDATA[
    /// services.AddSwaggerGen(c =>
    /// {
    ///     c.SwaggerDoc("v1", new OpenApiInfo { Title = "Main API", Version = "v1" });
    ///     c.SwaggerDoc("Test", new OpenApiInfo { Title = "Diagnostics", Version = "dev" });
    ///     c.ExcludeDevOnlyAndGroupByApiExplorerGroup(env, defaultGroup: "v1");
    /// });
    /// ]]></code>
    /// </para>
    /// </remarks>
    public static SwaggerGenOptions ExcludeDevelopmentOnlyAndGroupByApiExplorerGroup(
        this SwaggerGenOptions c, IWebHostEnvironment env, string defaultGroup = "v1")
    {
        c.DocInclusionPredicate((docName, apiDesc) =>
        {
            // Hide dev-only outside Development
            if (!env.IsDevelopment())
            {
                var hasDevOnly = apiDesc.TryGetMethodInfo(out var mi)
                                 && (mi.GetCustomAttributes(true).OfType<DevelopmentOnlyAttribute>().Any()
                                     || mi.DeclaringType?.GetCustomAttributes(true).OfType<DevelopmentOnlyAttribute>()
                                         .Any() == true);

                if (hasDevOnly)
                {
                    return false;
                }
            }

            // Send each action to the correct doc by GroupName (or fallback)
            var group = apiDesc.GroupName ?? defaultGroup;
            return string.Equals(group, docName, StringComparison.OrdinalIgnoreCase);
        });

        return c;
    }
}
