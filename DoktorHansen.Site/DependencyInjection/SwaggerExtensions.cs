using System.Reflection;
using DoktorHansen.WebInfra;
using Microsoft.OpenApi.Models;

namespace DoktorHansen.Site.DependencyInjection;

/// <summary>
/// Swagger/OpenAPI DI helpers, including XML docs and environment-aware filtering.
/// </summary>
public static class SwaggerExtensions
{
    /// <summary>
    /// Registers Swagger/OpenAPI generation, including XML comments and environment-aware filtering.
    /// </summary>
    /// <param name="services">The service collection to extend.</param>
    /// <param name="environment">Current hosting environment.</param>
    /// <returns>The same <see cref="IServiceCollection"/> for chaining.</returns>
    /// <remarks>
    /// <list type="bullet">
    ///   <item><description>
    ///   Registers a public <c>v1</c> document for production APIs.
    ///   </description></item>
    ///   <item><description>
    ///   In <c>Development</c>, also registers a separate <c>Test</c> document
    ///   (for endpoints grouped via <c>[ApiExplorerSettings(GroupName = "Test")]</c>).
    ///   </description></item>
    ///   <item><description>
    ///   Includes XML documentation from the application assembly and any referenced
    ///   assemblies that emit XML in the output folder.
    ///   </description></item>
    ///   <item><description>
    ///   Automatically hides endpoints decorated with <see cref="DevelopmentOnlyAttribute"/>
    ///   when not in Development, and routes actions into the correct Swagger document
    ///   according to <see cref="Microsoft.AspNetCore.Mvc.ApiExplorer.ApiDescription.GroupName"/>.
    ///   This behavior is provided by
    ///   <see cref="SwaggerDevelopmentOnlyExtensions.ExcludeDevelopmentOnlyAndGroupByApiExplorerGroup(Swashbuckle.AspNetCore.SwaggerGen.SwaggerGenOptions, Microsoft.AspNetCore.Hosting.IWebHostEnvironment, string)"/>.
    ///   </description></item>
    /// </list>
    /// </remarks>
    public static IServiceCollection AddSwaggerWithXmlDocs(
        this IServiceCollection services,
        IWebHostEnvironment environment)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(c =>
        {
            c.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "DoktorHansen.Site API",
                Version = "v1",
                Description = "Site APIs"
            });

            if (environment.IsDevelopment())
            {
                c.SwaggerDoc("Test", new OpenApiInfo
                {
                    Title = "DoktorHansen.Site – Test",
                    Version = "dev",
                    Description = "Diagnostics and error-simulation endpoints (development only)"
                });
            }

            var thisXml = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
            var thisXmlPath = Path.Combine(AppContext.BaseDirectory, thisXml);
            if (File.Exists(thisXmlPath))
            {
                c.IncludeXmlComments(thisXmlPath, includeControllerXmlComments: true);
            }

            foreach (var xml in Directory.EnumerateFiles(AppContext.BaseDirectory, "*.xml"))
            {
                if (!string.Equals(xml, thisXmlPath, StringComparison.OrdinalIgnoreCase))
                {
                    c.IncludeXmlComments(xml, includeControllerXmlComments: true);
                }
            }

            c.SupportNonNullableReferenceTypes();
            c.DescribeAllParametersInCamelCase();

            c.ExcludeDevelopmentOnlyAndGroupByApiExplorerGroup(environment, defaultGroup: "v1");

            c.OperationFilter<ProblemDetailsOperationFilter>();
        });

        return services;
    }
}
