using System.Management.Automation.Language;
using CSharpier.Core.DocTypes;

namespace CSharpier.Core.PowerShell.AstPrinters;

internal static class StatementBlock
{
    internal static Doc Print(StatementBlockAst node, PrintContext context)
    {
        return Print(node, context, null);
    }

    // Comments inside the header of a statement, such as in front of the ) of a condition, move
    // into the block.
    internal static Doc Print(StatementBlockAst node, PrintContext context, Ast? header)
    {
        var (beforeBrace, afterBrace) = context.PrintCommentsAroundBrace(node.Extent.StartOffset);
        var firstComments = new List<IScriptExtent>();
        if (header is not null)
        {
            firstComments.AddRange(
                context.GetUnprintedComments(context.GetTrailingComments(header))
            );
        }

        firstComments.AddRange(context.GetUnprintedComments(context.GetLeadingComments(node)));

        var statements = Statements.Print(
            node.Statements,
            node.Traps,
            context,
            node,
            firstComments
        );
        if (statements == Doc.Null)
        {
            return afterBrace == Doc.Null
                ? Doc.Concat(beforeBrace, "{ }")
                : Doc.Concat(beforeBrace, "{", afterBrace, Doc.HardLine, "}");
        }

        return Doc.Concat(
            beforeBrace,
            "{",
            afterBrace,
            Doc.Indent(Doc.HardLine, statements),
            Doc.HardLine,
            "}"
        );
    }

    // A block that was on one line with a single statement stays on one line when it fits.
    internal static Doc PrintCompact(StatementBlockAst node, PrintContext context, Ast? header)
    {
        if (
            Layout.IsMultiLine(node)
            || (header is not null && context.GetTrailingComments(header).Count > 0)
            || node.Statements.Count != 1
            || node.Traps is { Count: > 0 }
            || context.HasCommentIn(node.Extent)
            || context.GetUnprintedComments(context.GetLeadingComments(node)).Any()
        )
        {
            return Print(node, context, header);
        }

        return Doc.Group(
            "{",
            Doc.Indent(Doc.Line, Node.Print(node.Statements[0], context)),
            Doc.Line,
            "}"
        );
    }

    // Prints the keyword that follows the closing brace of a block, such as else or catch. Comments
    // between the brace and the keyword stay on their own lines in front of the keyword.
    internal static Doc PrintKeywordAfter(
        Ast previousBlock,
        Ast next,
        string keyword,
        PrintContext context
    )
    {
        return Doc.Concat(PrintSeparatorAfter(previousBlock, next, context), keyword);
    }

    // Comments after the keyword are left for the printer of the next node.
    internal static Doc PrintSeparatorAfter(Ast previousBlock, Ast next, PrintContext context)
    {
        var keywordStart = context.GetTokenAfter(previousBlock.Extent.EndOffset)?.Extent.StartOffset
            ?? next.Extent.StartOffset;
        var docs = new List<Doc>
        {
            context.PrintTrailingComments(previousBlock, before: keywordStart),
        };
        foreach (var comment in context.GetUnprintedComments(context.GetLeadingComments(next)))
        {
            if (comment.StartOffset >= keywordStart)
            {
                break;
            }

            docs.Add(Doc.HardLine);
            docs.Add(context.PrintComment(comment));
        }

        if (docs.Count == 1 && docs[0] == Doc.Null)
        {
            return " ";
        }

        docs.Add(Doc.HardLine);
        return Doc.Concat(docs);
    }

    internal static Doc PrintInParens(
        string open,
        Ast owner,
        StatementBlockAst node,
        PrintContext context
    )
    {
        if (node.Traps is { Count: > 0 })
        {
            return Verbatim.Print(owner.Extent, context);
        }

        var forceBreak =
            node.Statements.Count > 1
            || context.GetDanglingComments(node).Count > 0
            || (
                node.Statements.Count == 1
                && context.GetStartLine(node.Statements[0]) != owner.Extent.StartLineNumber
            );

        var statements = Statements.Print(node.Statements, null, context, node);
        if (statements == Doc.Null)
        {
            return open + ")";
        }

        return forceBreak
            ? Doc.Concat(open, Doc.Indent(Doc.HardLine, statements), Doc.HardLine, ")")
            : Doc.Group(open, Doc.Indent(Doc.SoftLine, statements), Doc.SoftLine, ")");
    }
}
