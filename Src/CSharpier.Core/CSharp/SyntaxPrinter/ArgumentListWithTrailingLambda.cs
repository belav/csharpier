using CSharpier.Core.CSharp.SyntaxPrinter.SyntaxNodePrinters;
using CSharpier.Core.DocTypes;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CSharpier.Core.CSharp.SyntaxPrinter;

internal static class ArgumentListWithTrailingLambda
{
    public static Doc Print(
        SeparatedSyntaxList<ArgumentSyntax> arguments,
        LambdaExpressionSyntax lastLambda,
        CSharpPrintingContext context
    )
    {
        // the body of the lambda is printed once and shared by every layout, printing it for each
        // layout makes nested calls with trailing lambdas exponential.
        // the head can't be shared because PropagateBreaks rewrites the lines inside of the ForceFlat in wrap
        Doc lambdaHead;
        Doc lambdaBody;
        Doc printedLambda;
        Doc? expressionBody;
        bool bodyIsBraced;
        if (lastLambda is SimpleLambdaExpressionSyntax simpleLambda)
        {
            bodyIsBraced =
                simpleLambda.Body
                    is BlockSyntax
                        or ObjectCreationExpressionSyntax
                        or AnonymousObjectCreationExpressionSyntax;

            expressionBody =
                simpleLambda.Body is BlockSyntax ? null : Node.Print(simpleLambda.Body, context);
            lambdaBody = expressionBody is null
                ? SimpleLambdaExpression.PrintBody(simpleLambda, context)
                : SimpleLambdaExpression.PrintExpressionBody(simpleLambda, expressionBody);
            printedLambda = Doc.Group(
                SimpleLambdaExpression.PrintHead(simpleLambda, context),
                lambdaBody
            );
            lambdaHead = SimpleLambdaExpression.PrintHead(simpleLambda, context);
        }
        else if (lastLambda is ParenthesizedLambdaExpressionSyntax parenthesizedLambda)
        {
            bodyIsBraced = parenthesizedLambda.Block is not null;
            expressionBody = bodyIsBraced ? null : Node.Print(parenthesizedLambda.Body, context);
            var printedBody = expressionBody is null
                ? ParenthesizedLambdaExpression.PrintBody(parenthesizedLambda, context)
                : ParenthesizedLambdaExpression.PrintExpressionBody(
                    parenthesizedLambda,
                    expressionBody
                );
            printedLambda = Doc.Concat(
                ParenthesizedLambdaExpression.PrintHead(parenthesizedLambda, context),
                printedBody
            );
            lambdaHead = ParenthesizedLambdaExpression.PrintHead(parenthesizedLambda, context);
            lambdaBody = expressionBody is null
                ? printedBody
                : Doc.Indent(Doc.Line, expressionBody);
        }
        else
        {
            return PrintChop(arguments, Argument.Print, context);
        }

        var lastArgument = arguments[^1];
        var printedLastArgument = Doc.Concat(
            Argument.PrintModifiers(lastArgument, context),
            printedLambda
        );
        var chop = PrintChop(
            arguments,
            (argument, printContext) =>
                argument == lastArgument
                    ? printedLastArgument
                    : Argument.Print(argument, printContext),
            context
        );

        var flatParts = new List<Doc>((arguments.Count - 1) * 3 + 2);
        for (var x = 0; x < arguments.Count - 1; x++)
        {
            flatParts.Add(Argument.Print(arguments[x], context));
            flatParts.Add(Token.Print(arguments.GetSeparator(x), context));
            flatParts.Add(" ");
        }

        flatParts.Add(Argument.PrintModifiers(arguments[^1], context));
        flatParts.Add(lambdaHead);

        if (flatParts.Any(DocUtilities.ContainsBreak))
        {
            return chop;
        }

        if (
            expressionBody is not null
            && !bodyIsBraced
            && !Token.IsMultiLineRawString(lastLambda.Body)
            && DocUtilities.ContainsBreak(lambdaBody)
        )
        {
            var forcedWrap = Doc.Concat(
                Doc.ForceFlat(flatParts),
                Doc.Indent(Doc.HardLine, Doc.Group(expressionBody)),
                Doc.HardLine
            );

            return Doc.Concat(Doc.ConditionalGroup(forcedWrap, forcedWrap, chop), Doc.BreakParent);
        }

        var wrap = Doc.Concat(
            Doc.ForceFlat(flatParts),
            lambdaBody,
            bodyIsBraced ? Doc.Null : Doc.SoftLine
        );

        return Doc.ConditionalGroup(wrap, wrap, chop);
    }

    private static Doc PrintChop(
        SeparatedSyntaxList<ArgumentSyntax> arguments,
        Func<ArgumentSyntax, CSharpPrintingContext, Doc> printArgument,
        CSharpPrintingContext context
    )
    {
        return Doc.Concat(
            Doc.Indent(
                Doc.SoftLine,
                SeparatedSyntaxList.Print(arguments, printArgument, Doc.Line, context)
            ),
            Doc.SoftLine
        );
    }
}
