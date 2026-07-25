using DoktorHansen.Common.Extensions;

namespace DoktorHansen.Common.Test.Extensions;

public sealed class StringExtensionsTests
{
    // ── ReplaceWhiteSpaces ──────────────────────────────────────────────────────

    [Theory]
    [InlineData("Hello   World\tAgain", "-", "Hello-World-Again")]
    [InlineData("a\tb\nc\rd", "_", "a_b_c_d")]
    [InlineData("  leading and   multiple   spaces  ", ".", ".leading.and.multiple.spaces.")]
    public void ReplaceWhiteSpaces_Should_Replace_All_Whitespace_With_Replacement(string input, string replacement, string expected)
    {
        // Act
        var result = input.ReplaceWhiteSpaces(replacement);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void ReplaceWhiteSpaces_Should_Replace_Unicode_Whitespace()
    {
        // Arrange (\u00A0 = NO-BREAK SPACE; \u2003 = EM SPACE)
        var input = "foo\u00A0bar\u2003baz";

        // Act
        var result = input.ReplaceWhiteSpaces("-");

        // Assert
        result.Should().Be("foo-bar-baz");
    }

    [Fact]
    public void ReplaceWhiteSpaces_When_EmptyString_Should_Return_Empty()
    {
        // Act
        var result = string.Empty.ReplaceWhiteSpaces("-");

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void ReplaceWhiteSpaces_When_Input_Is_Null_Should_Return_Null()
    {
        // Arrange
        string? input = null;

        // Act
        var result = input.ReplaceWhiteSpaces("-");

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void ReplaceWhiteSpaces_When_Replacement_Is_Null_Should_Throw()
    {
        // Act
        var act = () => "abc".ReplaceWhiteSpaces(null!);

        // Assert
        act.Should()
           .Throw<ArgumentNullException>()
           .WithParameterName("replacement");
    }

    // ── RemoveWhiteSpaces ───────────────────────────────────────────────────────

    [Theory]
    [InlineData(" a b \t c ", "abc")]
    [InlineData("one\rtwo\nthree", "onetwothree")]
    [InlineData("\t \n \r", "")]
    public void RemoveWhiteSpaces_Should_Remove_All_Whitespace(string input, string expected)
    {
        // Act
        var result = input.RemoveWhiteSpaces();

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void RemoveWhiteSpaces_Should_Remove_Unicode_Whitespace()
    {
        // Arrange
        var input = "foo\u00A0bar\u2003baz";

        // Act
        var result = input.RemoveWhiteSpaces();

        // Assert
        result.Should().Be("foobarbaz");
    }

    [Fact]
    public void RemoveWhiteSpaces_When_EmptyString_Should_Return_Empty()
    {
        // Act
        var result = string.Empty.RemoveWhiteSpaces();

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void RemoveWhiteSpaces_When_Input_Is_Null_Should_Return_Null()
    {
        // Arrange
        string? input = null;

        // Act
        var result = input.RemoveWhiteSpaces();

        // Assert
        result.Should().BeNull();
    }
}
