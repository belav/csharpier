using AwesomeAssertions;
using CSharpier.Core;
using CSharpier.Core.CSharp;

namespace CSharpier.Tests;

public class DeepRecursionTests
{
    [Test]
    public async Task Format_Should_Format_Long_Concatenated_String()
    {
        var result = await FormatAsync(ConcatenatedString(1000));

        result.FailureMessage.Should().BeEmpty();
        result.ErrorDiagnostics.Should().BeEmpty();
        result.Code.Should().NotBeEmpty();
    }

    [Test]
    public async Task Format_Should_Return_Error_For_Deep_Recursion()
    {
        var result = await FormatAsync(ConcatenatedString(100_000));

        result.FailureMessage.Should().Be("We can't handle this deep of recursion yet.");
    }

    [Test]
    public async Task Format_Should_Return_Error_For_Long_Member_Chain()
    {
        var code =
            "class ClassName { void Method() { value"
            + string.Concat(Enumerable.Repeat(".Call()", 100_000))
            + "; } }";

        var result = await FormatAsync(code);

        result.FailureMessage.Should().Be("We can't handle this deep of recursion yet.");
    }

    private static Task<CodeFormatterResult> FormatAsync(string code)
    {
        return CSharpFormatter.FormatAsync(
            code,
            new PrinterOptions(Formatter.CSharp, XmlWhitespaceSensitivity.Strict)
        );
    }

    private static string ConcatenatedString(int count)
    {
        return "public class ClassName { private string field = "
            + string.Join(" + ", Enumerable.Repeat("\"1\"", count))
            + "; }";
    }
}
