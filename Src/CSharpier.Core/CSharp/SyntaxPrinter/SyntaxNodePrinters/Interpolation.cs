using CSharpier.Core.DocTypes;
using CSharpier.Core.Utilities;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CSharpier.Core.CSharp.SyntaxPrinter.SyntaxNodePrinters;

internal static class Interpolation
{
    public static Doc Print(InterpolationSyntax node, CSharpPrintingContext context)
    {
        using var docs = new DocListBuilder(8);
        docs.Add(Token.Print(node.OpenBraceToken, context));
        docs.Add(Node.Print(node.Expression, context));

        if (node.AlignmentClause != null)
        {
            docs.Add(
                Token.HasComments(node.AlignmentClause.CommaToken)
                    ? Token.PrintWithSuffix(node.AlignmentClause.CommaToken, " ", context)
                    : Token.Print(node.AlignmentClause.CommaToken, context),
                Node.Print(node.AlignmentClause.Value, context)
            );
        }
        if (node.FormatClause != null)
        {
            docs.Add(
                Token.Print(node.FormatClause.ColonToken, context),
                Token.Print(node.FormatClause.FormatStringToken, context)
            );
        }

        docs.Add(Token.Print(node.CloseBraceToken, context));
        return Doc.Concat(docs);
    }
}
