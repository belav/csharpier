using System.Management.Automation.Language;
using CSharpier.Core.DocTypes;

namespace CSharpier.Core.PowerShell.AstPrinters;

internal static class ParenExpression
{
    public static Doc Print(ParenExpressionAst node, PrintContext context)
    {
        var inlineComments = context.HasOnlyInlineLeadingComments(node.Pipeline);
        var leadingComments = context.PrintLeadingComments(node.Pipeline);
        var contents = Node.Print(node.Pipeline, context);
        var trailingComments = context.PrintTrailingComments(node.Pipeline);
        if (leadingComments != Doc.Null && inlineComments && trailingComments == Doc.Null)
        {
            contents = Doc.Concat(leadingComments, contents);
        }
        else if (leadingComments != Doc.Null || trailingComments != Doc.Null)
        {
            return Doc.Concat(
                "(",
                Doc.Indent(Doc.HardLine, leadingComments, contents, trailingComments),
                Doc.HardLine,
                ")"
            );
        }

        if (
            Layout.BreaksInsideParens(node.Pipeline)
            || (
                node.Parent is CommandAst or CommandParameterAst
                && IsCommandThatCannotBreak(node.Pipeline)
            )
        )
        {
            return Doc.Group("(", Doc.Indent(Doc.SoftLine, contents), Doc.SoftLine, ")");
        }

        return Doc.Concat("(", contents, ")");
    }

    // A command cannot break between its arguments without a backtick, so when a command in a
    // ( ) argument of another command does not fit, it goes on its own line between the
    // parentheses. A command with an argument that breaks by itself, such as a script block,
    // stays next to the parentheses.
    private static bool IsCommandThatCannotBreak(PipelineBaseAst node)
    {
        return node is PipelineAst { PipelineElements.Count: 1, Background: false } pipeline
            && pipeline.PipelineElements[0] is CommandAst command
            && !Layout.IsMultiLine(command)
            && command.CommandElements.All(element =>
                element switch
                {
                    CommandParameterAst parameter => parameter.Argument is null
                        || Layout.HasNoBreakPoint(parameter.Argument),
                    ExpressionAst expression => Layout.HasNoBreakPoint(expression),
                    _ => false,
                }
            );
    }
}
