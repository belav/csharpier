using CSharpier.Core.DocTypes;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CSharpier.Core.CSharp.SyntaxPrinter.SyntaxNodePrinters;

internal static class SimpleLambdaExpression
{
    public static Doc Print(SimpleLambdaExpressionSyntax node, CSharpPrintingContext context)
    {
        return Doc.Group(PrintHead(node, context), PrintBody(node, context));
    }

    public static Doc PrintHead(SimpleLambdaExpressionSyntax node, CSharpPrintingContext context)
    {
        return Doc.Concat(
            Modifiers.PrintSorted(node.Modifiers, context),
            Node.Print(node.Parameter, context),
            " ",
            Token.Print(node.ArrowToken, context)
        );
    }

    public static Doc PrintBody(SimpleLambdaExpressionSyntax node, CSharpPrintingContext context)
    {
        return node.Body is BlockSyntax blockSyntax
            ? Block.Print(blockSyntax, context)
            : PrintExpressionBody(node, Node.Print(node.Body, context));
    }

    public static Doc PrintExpressionBody(SimpleLambdaExpressionSyntax node, Doc body)
    {
        return node.Body switch
        {
            ObjectCreationExpressionSyntax or AnonymousObjectCreationExpressionSyntax => Doc.Group(
                " ",
                body
            ),
            _ when Token.IsMultiLineRawString(node.Body) => Doc.Concat(" ", body),
            _ => Doc.Indent(Doc.Line, body),
        };
    }
}
