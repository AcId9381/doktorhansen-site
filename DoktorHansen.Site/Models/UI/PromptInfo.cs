namespace DoktorHansen.Site.Models.Ui;

/// <summary>
/// Represents the data required to render the terminal-style prompt
/// in the site header.
/// </summary>
public sealed class PromptInfo
{
    /// <summary>
    /// Gets or sets the user name displayed in the prompt.
    /// Defaults to <c>guest</c> if no authenticated user is present.
    /// </summary>
    public required string User { get; init; }

    /// <summary>
    /// Gets or sets the host label displayed in the prompt.
    /// Usually derived from configuration or the current environment.
    /// </summary>
    public required string HostLabel { get; init; }

    /// <summary>
    /// Gets or sets the display path shown in the prompt.
    /// Examples: <c>~</c>, <c>/account</c>, <c>/.../details</c>.
    /// </summary>
    public required string Path { get; init; }

    /// <summary>
    /// Gets or sets the full, raw request path from the HTTP context.
    /// </summary>
    public required string RawPath { get; init; }
}