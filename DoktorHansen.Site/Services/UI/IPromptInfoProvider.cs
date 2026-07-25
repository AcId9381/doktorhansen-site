using DoktorHansen.Site.Models.Ui;
using Microsoft.AspNetCore.Http;

namespace DoktorHansen.Site.Services.Ui;

/// <summary>
/// Defines a service that builds <see cref="PromptInfo"/> models
/// from the current HTTP context.
/// </summary>
public interface IPromptInfoProvider
{
    /// <summary>
    /// Creates a <see cref="PromptInfo"/> instance based on the specified
    /// <see cref="HttpContext"/>.
    /// </summary>
    /// <param name="httpContext">
    /// The current HTTP context from which to derive user, host, and path data.
    /// </param>
    /// <returns>
    /// A populated <see cref="PromptInfo"/> instance containing values for
    /// <c>User</c>, <c>HostLabel</c>, <c>Path</c>, and <c>RawPath</c>.
    /// </returns>
    PromptInfo Get(HttpContext httpContext);
}