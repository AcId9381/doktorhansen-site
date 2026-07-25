using System.Text.RegularExpressions;

namespace DoktorHansen.Common.Extensions;

/// <summary>
/// Provides extension methods for working with whitespace in strings.
/// </summary>
public static partial class StringExtensions
{
    /// <summary>
    /// Replaces all whitespace characters in the string with the specified <paramref name="replacement"/>.
    /// </summary>
    /// <param name="str">The input string to process. If <c>null</c>, the method returns <c>null</c>.</param>
    /// <param name="replacement">The string that will replace each sequence of whitespace.</param>
    /// <returns>
    /// A new string where all whitespace characters have been replaced with <paramref name="replacement"/>,
    /// or <c>null</c> if <paramref name="str"/> is <c>null</c>.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="replacement"/> is <c>null</c>.</exception>
    /// <remarks>
    /// Uses a compiled regular expression (<c>\s+</c>) to match all consecutive whitespace characters.
    /// This includes spaces, tabs, newlines, and other Unicode whitespace.
    /// </remarks>
    /// <example>
    /// <code>
    /// string input = "Hello   World\tAgain";
    /// string result = input.ReplaceWhiteSpaces("-");
    /// // result == "Hello-World-Again"
    ///
    /// string? nullInput = null;
    /// string? nullResult = nullInput.ReplaceWhiteSpaces("-");
    /// // nullResult == null
    /// </code>
    /// </example>
    public static string? ReplaceWhiteSpaces(this string? str, string replacement)
    {
        ArgumentNullException.ThrowIfNull(replacement);
        return string.IsNullOrEmpty(str) ? str : MyRegex().Replace(str, replacement);
    }

    /// <summary>
    /// Removes all whitespace characters from the string.
    /// </summary>
    /// <param name="str">The input string to process. If <c>null</c>, the method returns <c>null</c>.</param>
    /// <returns>
    /// A new string with all whitespace characters removed, or <c>null</c> if <paramref name="str"/> is <c>null</c>.
    /// </returns>
    /// <remarks>
    /// Uses a compiled regular expression (<c>\s+</c>) to match all consecutive whitespace characters.
    /// This includes spaces, tabs, newlines, and other Unicode whitespace.
    /// </remarks>
    /// <example>
    /// <code>
    /// string input = " a b \t c ";
    /// string result = input.RemoveWhiteSpaces();
    /// // result == "abc"
    ///
    /// string? nullInput = null;
    /// string? nullResult = nullInput.RemoveWhiteSpaces();
    /// // nullResult == null
    /// </code>
    /// </example>
    public static string? RemoveWhiteSpaces(this string? str) =>
        string.IsNullOrEmpty(str)
            ? str
            : MyRegex().Replace(str, string.Empty);

    /// <summary>
    /// A compiled regular expression that matches one or more whitespace characters (<c>\s+</c>).
    /// </summary>
    [GeneratedRegex(@"\s+")]
    private static partial Regex MyRegex();
}
