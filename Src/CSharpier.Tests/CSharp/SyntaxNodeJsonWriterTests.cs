using System.Text;
using AwesomeAssertions;
using CSharpier.Core.CSharp;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CSharpier.Tests.CSharp;

internal sealed class SyntaxNodeJsonWriterTests
{
    [Test]
    public void Should_Throw_For_Deeply_Nested_Syntax()
    {
        var code =
            "class ClassName { string field = "
            + string.Join(" + ", Enumerable.Repeat("\"1\"", 100_000))
            + "; }";
        var rootNode = (CompilationUnitSyntax)CSharpSyntaxTree.ParseText(code).GetRoot();

        var write = () =>
            SyntaxNodeJsonWriter.WriteCompilationUnitSyntax(new StringBuilder(), rootNode);

        write.Should().Throw<InsufficientExecutionStackException>();
    }
}
