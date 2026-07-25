using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace DoktorHansen.WebInfra;

/// <summary>
/// A Swagger <see cref="IOperationFilter"/> that ensures all API operations include
/// standardized <see cref="ProblemDetails"/> response definitions for common error codes.
/// </summary>
/// <remarks>
/// <para>
/// This filter adds RFC 7807 <c>application/problem+json</c> response types
/// for the following HTTP status codes, if they are not already documented:
/// </para>
/// <list type="bullet">
///   <item><description><c>401 Unauthorized</c></description></item>
///   <item><description><c>403 Forbidden</c></description></item>
///   <item><description><c>404 Not Found</c></description></item>
///   <item><description><c>500 Internal Server Error</c></description></item>
/// </list>
///
/// <para>
/// This helps maintain consistent and accurate OpenAPI documentation for error responses,
/// especially when your application uses <see cref="ProblemDetails"/>-based error handling
/// (for example, via <c>Hellang.Middleware.ProblemDetails</c> or a custom <see cref="ProblemDetailsFactory"/>).
/// </para>
///
/// <para>
/// The filter applies only to API endpoints—those attributed with
/// <see cref="ApiControllerAttribute"/> or located under an <c>/api/</c> route prefix.
/// Non-API endpoints (e.g., MVC or Razor Pages) are ignored.
/// </para>
/// </remarks>
/// <example>
/// Example registration in <c>Program.cs</c>:
/// <code><![CDATA[
/// builder.Services.AddSwaggerGen(c =>
/// {
///     c.OperationFilter<ProblemDetailsOperationFilter>();
/// });
/// ]]></code>
///
/// Example output in Swagger UI:
/// <code><![CDATA[
/// responses:
///   "401":
///     description: Unauthorized
///     content:
///       application/problem+json:
///         schema:
///           $ref: "#/components/schemas/ProblemDetails"
/// ]]></code>
/// </example>
public sealed class ProblemDetailsOperationFilter : IOperationFilter
{
    /// <summary>
    /// A reusable <see cref="OpenApiMediaType"/> definition for RFC 7807 <see cref="ProblemDetails"/>.
    /// </summary>
    private static readonly OpenApiMediaType ProblemDetailsMedia = new()
    {
        Schema = new OpenApiSchema
        {
            Reference = new OpenApiReference
            {
                Type = ReferenceType.Schema,
                Id   = nameof(ProblemDetails)
            }
        }
    };

    /// <summary>
    /// Applies the filter to the given OpenAPI operation, adding
    /// <c>application/problem+json</c> responses for common error status codes.
    /// </summary>
    /// <param name="operation">
    /// The <see cref="OpenApiOperation"/> representing the current endpoint.
    /// </param>
    /// <param name="context">
    /// The <see cref="OperationFilterContext"/> containing metadata about the operation.
    /// </param>
    /// <remarks>
    /// This method will:
    /// <list type="number">
    ///   <item><description>
    ///   Detect if the endpoint is part of an API (via <see cref="ApiControllerAttribute"/>
    ///   or <c>/api/</c> route).
    ///   </description></item>
    ///   <item><description>
    ///   If so, ensure standard 401, 403, 404, and 500 response entries exist in
    ///   <see cref="OpenApiOperation.Responses"/>, using <c>application/problem+json</c>.
    ///   </description></item>
    /// </list>
    /// </remarks>
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        // Determine whether this is an API operation.
        var isApi = context.ApiDescription.ActionDescriptor.EndpointMetadata
                        .OfType<ApiControllerAttribute>()
                        .Any()
                    || (context.ApiDescription.RelativePath?
                        .StartsWith("api/", StringComparison.OrdinalIgnoreCase) == true);

        if (!isApi)
        {
            return;
        }

        operation.Responses ??= new OpenApiResponses();

        AddIfMissing(operation, "401", "Unauthorized");
        AddIfMissing(operation, "403", "Forbidden");
        AddIfMissing(operation, "404", "Not Found");
        AddIfMissing(operation, "500", "Internal Server Error");
    }

    /// <summary>
    /// Adds a response definition to the OpenAPI operation if one does not already exist.
    /// </summary>
    /// <param name="op">The <see cref="OpenApiOperation"/> to modify.</param>
    /// <param name="statusCode">The HTTP status code (as a string) to add.</param>
    /// <param name="description">The human-readable description for the response.</param>
    private static void AddIfMissing(OpenApiOperation op, string statusCode, string description)
    {
        if (op.Responses.ContainsKey(statusCode))
        {
            return;
        }

        op.Responses[statusCode] = new OpenApiResponse
        {
            Description = description,
            Content = new Dictionary<string, OpenApiMediaType>
            {
                ["application/problem+json"] = ProblemDetailsMedia
            }
        };
    }
}
