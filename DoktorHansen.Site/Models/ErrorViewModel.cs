namespace DoktorHansen.Site.Models;

/// <summary>
/// View model used by error pages to display information about
/// the current error, request context, and environment.
/// </summary>
public class ErrorViewModel
{
    /// <summary>
    /// Indicates whether to show detailed exception information.
    /// Typically true in Development, false in Production.
    /// </summary>
    public bool ShowDetails { get; init; }

    /// <summary>
    /// The HTTP status code associated with the error, if available.
    /// </summary>
    public int? StatusCode { get; init; }

    /// <summary>
    /// The request path where the error occurred.
    /// </summary>
    public string? RequestPath { get; init; }

    /// <summary>
    /// The query string associated with the request, if any.
    /// </summary>
    public string? QueryString { get; init; }

    /// <summary>
    /// The exception message, if the error was caused by an exception.
    /// </summary>
    public string? ExceptionMessage { get; init; }

    /// <summary>
    /// The stack trace of the exception, if available.
    /// </summary>
    public string? StackTrace { get; init; }

    /// <summary>
    /// The UTC timestamp when the error was captured.
    /// </summary>
    public DateTime TimeStamp { get; init; } = DateTime.UtcNow;

    /// <summary>
    /// A unique trace identifier for this request,
    /// useful for correlating logs and error details.
    /// </summary>
    public string? TraceId { get; init; }
}