using System.Management.Automation.Language;
using System.Text.RegularExpressions;
using CSharpier.Core.DocTypes;

namespace CSharpier.Core.PowerShell;

internal sealed partial class PrintContext
{
    private readonly List<IScriptExtent> comments;
    private readonly bool[] printed;
    private readonly AttachedComments attachedComments;
    private readonly string source;
    private readonly Token[] tokens;

    [GeneratedRegex(
        @"^[\s#<]*\.(SYNOPSIS|DESCRIPTION|PARAMETER|EXAMPLE|INPUTS|OUTPUTS|NOTES|LINK|COMPONENT|ROLE|FUNCTIONALITY|FORWARDHELPTARGETNAME|FORWARDHELPCATEGORY|REMOTEHELPRUNSPACE|EXTERNALHELP)\b",
        RegexOptions.IgnoreCase | RegexOptions.Multiline | RegexOptions.CultureInvariant
    )]
    private static partial Regex HelpKeyword();

    internal int PrintingDepth { get; set; }

    internal PrintContext(ScriptBlockAst root, Token[] tokens, string source)
    {
        var comments = new List<IScriptExtent>();
        foreach (var token in tokens)
        {
            if (token.Kind == TokenKind.Comment)
            {
                comments.Add(token.Extent);
            }
        }

        this.source = source;
        this.tokens = tokens;
        this.comments = comments;
        this.printed = new bool[comments.Count];
        this.attachedComments = CommentAttacher.Attach(root, comments);
    }

    internal string GetText(int startOffset, int endOffset)
    {
        return this.source[startOffset..endOffset];
    }

    // The tokens that start in the range, without comments, new lines, and line continuations.
    // Printers that need a keyword, flag, name, or operator the tree does not have read it from
    // here, because the text between two nodes can also hold comments.
    internal List<Token> GetTokens(int startOffset, int endOffset)
    {
        var result = new List<Token>();
        for (
            var index = this.FindFirstTokenAtOrAfter(startOffset);
            index < this.tokens.Length && this.tokens[index].Extent.StartOffset < endOffset;
            index++
        )
        {
            if (!IsSkippedToken(this.tokens[index]))
            {
                result.Add(this.tokens[index]);
            }
        }

        return result;
    }

    internal Token? GetTokenAfter(int offset)
    {
        for (var index = this.FindFirstTokenAtOrAfter(offset); index < this.tokens.Length; index++)
        {
            if (!IsSkippedToken(this.tokens[index]))
            {
                return this.tokens[index];
            }
        }

        return null;
    }

    internal Token? GetTokenBefore(int offset)
    {
        for (var index = this.FindFirstTokenAtOrAfter(offset) - 1; index >= 0; index--)
        {
            if (!IsSkippedToken(this.tokens[index]))
            {
                return this.tokens[index];
            }
        }

        return null;
    }

    private static bool IsSkippedToken(Token token)
    {
        return token.Kind
            is TokenKind.Comment
                or TokenKind.NewLine
                or TokenKind.LineContinuation
                or TokenKind.EndOfInput;
    }

    private int FindFirstTokenAtOrAfter(int offset)
    {
        var low = 0;
        var high = this.tokens.Length;
        while (low < high)
        {
            var middle = (low + high) / 2;
            if (this.tokens[middle].Extent.StartOffset < offset)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        return low;
    }

    internal string GetTokenText(int startOffset, int endOffset)
    {
        return string.Concat(this.GetTokens(startOffset, endOffset).Select(o => o.Text));
    }

    internal bool HasCommentIn(IScriptExtent extent)
    {
        var index = this.FindFirstCommentAtOrAfter(extent.StartOffset);
        return index < this.comments.Count && this.comments[index].StartOffset < extent.EndOffset;
    }

    internal bool HasUnprintedCommentIn(IScriptExtent extent)
    {
        for (
            var index = this.FindFirstCommentAtOrAfter(extent.StartOffset);
            index < this.comments.Count && this.comments[index].StartOffset < extent.EndOffset;
            index++
        )
        {
            if (!this.printed[index])
            {
                return true;
            }
        }

        return false;
    }

    // The comments that start in the range and have not been printed, in source order.
    internal List<IScriptExtent> GetUnprintedCommentsIn(int startOffset, int endOffset)
    {
        var result = new List<IScriptExtent>();
        for (
            var index = this.FindFirstCommentAtOrAfter(startOffset);
            index < this.comments.Count && this.comments[index].StartOffset < endOffset;
            index++
        )
        {
            if (!this.printed[index])
            {
                result.Add(this.comments[index]);
            }
        }

        return result;
    }

    internal void MarkCommentsPrintedIn(IScriptExtent extent)
    {
        this.MarkCommentsPrintedIn(extent.StartOffset, extent.EndOffset);
    }

    internal void MarkCommentsPrintedIn(int startOffset, int endOffset)
    {
        for (
            var index = this.FindFirstCommentAtOrAfter(startOffset);
            index < this.comments.Count && this.comments[index].StartOffset < endOffset;
            index++
        )
        {
            this.printed[index] = true;
        }
    }

    internal IReadOnlyList<IScriptExtent> GetLeadingComments(Ast node)
    {
        return this.attachedComments.Leading.TryGetValue(node, out var list) ? list : [];
    }

    internal IReadOnlyList<IScriptExtent> GetTrailingComments(Ast node)
    {
        return this.attachedComments.Trailing.TryGetValue(node, out var list) ? list : [];
    }

    internal IReadOnlyList<IScriptExtent> GetDanglingComments(Ast node)
    {
        return this.attachedComments.Dangling.TryGetValue(node, out var list) ? list : [];
    }

    // The line a node starts on once its leading comments are counted as part of it.
    internal int GetStartLine(Ast node)
    {
        var leading = this.GetLeadingComments(node);
        return leading.Count > 0 ? leading[0].StartLineNumber : GetOwnStartLine(node);
    }

    // The attributes of a param block, such as [CmdletBinding()], sit in front of its extent.
    internal static int GetOwnStartOffset(Ast node)
    {
        var startOffset = node.Extent.StartOffset;
        if (node is ParamBlockAst paramBlock)
        {
            foreach (var attribute in paramBlock.Attributes)
            {
                startOffset = Math.Min(startOffset, attribute.Extent.StartOffset);
            }
        }

        return startOffset;
    }

    internal static int GetOwnStartLine(Ast node)
    {
        var startLine = node.Extent.StartLineNumber;
        if (node is ParamBlockAst paramBlock)
        {
            foreach (var attribute in paramBlock.Attributes)
            {
                startLine = Math.Min(startLine, attribute.Extent.StartLineNumber);
            }
        }

        return startLine;
    }

    internal IEnumerable<IScriptExtent> GetUnprintedComments(IReadOnlyList<IScriptExtent> list)
    {
        foreach (var comment in list)
        {
            if (!this.IsPrinted(comment))
            {
                yield return comment;
            }
        }
    }

    internal int GetEndLine(Ast node)
    {
        var trailing = this.GetTrailingComments(node);
        return trailing.Count > 0 ? trailing[^1].EndLineNumber : node.Extent.EndLineNumber;
    }

    // Node.Print calls this for every node. Comments are only printed here for nodes that sit on
    // their own lines, where a line comment cannot swallow the code that follows it. For any other
    // node the comments stay unprinted unless the parent's printer prints them itself with
    // PrintLeadingComments/PrintTrailingComments, and an unprinted comment makes the nearest
    // ancestor print verbatim.
    internal Doc WrapWithComments(Ast node, Doc doc)
    {
        if (!CanPrintCommentsAround(node))
        {
            return doc;
        }

        var leading = this.PrintLeadingComments(node);
        var trailing = this.PrintTrailingComments(node);
        if (leading == Doc.Null && trailing == Doc.Null)
        {
            return doc;
        }

        return Doc.Concat(leading, doc, trailing);
    }

    private static bool CanPrintCommentsAround(Ast node)
    {
        return node is ParamBlockAst
            || (node is StatementAst && node.Parent is NamedBlockAst or StatementBlockAst);
    }

    // Prints the leading comments of a node, each followed by a line break when the source had one
    // and by a space otherwise.
    internal Doc PrintLeadingComments(Ast node)
    {
        var leading = this.GetLeadingComments(node);
        if (leading.Count == 0)
        {
            return Doc.Null;
        }

        var docs = new List<Doc>();
        for (var index = 0; index < leading.Count; index++)
        {
            var comment = leading[index];
            if (this.IsPrinted(comment))
            {
                continue;
            }

            var nextStartLine =
                index + 1 < leading.Count
                    ? leading[index + 1].StartLineNumber
                    : GetOwnStartLine(node);

            docs.Add(this.PrintComment(comment));
            if (comment.EndLineNumber == nextStartLine)
            {
                docs.Add(" ");
            }
            else
            {
                docs.Add(Doc.HardLine);
                if (nextStartLine - comment.EndLineNumber > 1)
                {
                    docs.Add(Doc.HardLine);
                }

                if (
                    index == leading.Count - 1
                    && nextStartLine - comment.EndLineNumber > 2
                    && node is FunctionDefinitionAst
                    && leading.Any(IsHelpComment)
                )
                {
                    docs.Add(Doc.HardLine);
                }
            }
        }

        return docs.Count == 0 ? Doc.Null : Doc.Concat(docs);
    }

    // PowerShell reads a help comment as the help of the function that follows it unless more than
    // one blank line separates them. With two or more blank lines it is the help of the script, so
    // two of them are kept.
    private static bool IsHelpComment(IScriptExtent comment)
    {
        return HelpKeyword().IsMatch(comment.Text);
    }

    // Prints the trailing comments of a node that start before the offset. A line comment forces a
    // line break after it.
    internal Doc PrintTrailingComments(Ast node, int before = int.MaxValue)
    {
        var trailing = this.GetTrailingComments(node);
        if (trailing.Count == 0)
        {
            return Doc.Null;
        }

        var docs = new List<Doc>();
        foreach (var comment in trailing)
        {
            if (comment.StartOffset >= before)
            {
                break;
            }

            if (this.IsPrinted(comment))
            {
                continue;
            }

            if (IsLineComment(comment))
            {
                this.MarkPrinted(comment);
                docs.Add(Doc.TrailingComment(comment.Text, CommentType.SingleLine));
                docs.Add(Doc.BreakParent);
            }
            else
            {
                docs.Add(" ");
                docs.Add(this.PrintComment(comment));
            }
        }

        return docs.Count == 0 ? Doc.Null : Doc.Concat(docs);
    }

    // Prints comments that stay between two parts of a header, from right after the part in front
    // of them to right before the part after them. A comment stays on the line of the text in front
    // of it when the source had it there. The part after the last comment goes on a new line after
    // a line comment or when the source had it on a later line.
    internal Doc PrintCommentsInPlace(
        IReadOnlyList<IScriptExtent> comments,
        int previousEndLine,
        int nextStartLine,
        bool spaceIsPrinted = false
    )
    {
        if (comments.Count == 0)
        {
            return Doc.Null;
        }

        var docs = new List<Doc>();
        foreach (var comment in comments)
        {
            if (comment.StartLineNumber != previousEndLine)
            {
                docs.Add(Doc.HardLine);
            }
            else if (docs.Count > 0 || !spaceIsPrinted)
            {
                docs.Add(" ");
            }

            docs.Add(this.PrintComment(comment));
            previousEndLine = comment.EndLineNumber;
        }

        docs.Add(
            IsLineComment(comments[^1]) || nextStartLine != previousEndLine ? Doc.HardLine : " "
        );
        return Doc.Concat(docs);
    }

    // Prints the comments next to an opening brace that has a space printed in front of it. The
    // comments between the token in front of the brace and the brace stay in front of it, and the
    // comments after the brace on its line stay there when the code after them is on a later line.
    internal (Doc Before, Doc After) PrintCommentsAroundBrace(int braceOffset)
    {
        var brace = this.GetTokenAfter(braceOffset)!;
        var previous = this.GetTokenBefore(braceOffset);
        var before = previous is null
            ? Doc.Null
            : this.PrintCommentsInPlace(
                this.GetUnprintedCommentsIn(previous.Extent.EndOffset, braceOffset),
                previous.Extent.EndLineNumber,
                brace.Extent.StartLineNumber,
                spaceIsPrinted: true
            );

        var next = this.GetTokenAfter(brace.Extent.EndOffset);
        if (next is not null && next.Extent.StartLineNumber == brace.Extent.EndLineNumber)
        {
            return (before, Doc.Null);
        }

        var after = new List<Doc>();
        foreach (
            var comment in this.GetUnprintedCommentsIn(
                brace.Extent.EndOffset,
                next?.Extent.StartOffset ?? this.source.Length
            )
        )
        {
            if (comment.StartLineNumber != brace.Extent.EndLineNumber)
            {
                break;
            }

            after.Add(" ");
            after.Add(this.PrintComment(comment));
        }

        return (before, after.Count == 0 ? Doc.Null : Doc.Concat(after));
    }

    // Prints the block comments after a node that come before the offset, such as before the | or
    // operator that follows the node, so they stay in front of it.
    internal Doc PrintTrailingBlockCommentsBefore(Ast node, int offset)
    {
        var docs = new List<Doc>();
        foreach (var comment in this.GetUnprintedComments(this.GetTrailingComments(node)))
        {
            if (IsLineComment(comment) || comment.StartOffset >= offset)
            {
                break;
            }

            docs.Add(" ");
            docs.Add(this.PrintComment(comment));
        }

        return docs.Count == 0 ? Doc.Null : Doc.Concat(docs);
    }

    // Prints one comment and records that it was printed. A block comment that starts its line
    // moves as a whole: the lines after the first that share the first line's indentation are
    // printed at the new indentation, and any other line is kept exactly as written.
    internal Doc PrintComment(IScriptExtent comment)
    {
        if (IsLineComment(comment) || comment.StartLineNumber == comment.EndLineNumber)
        {
            return Verbatim.Print(comment, this);
        }

        var lineStart = comment.StartOffset;
        while (lineStart > 0 && this.source[lineStart - 1] is not ('\n' or '\r'))
        {
            lineStart--;
        }

        var prefix = this.source[lineStart..comment.StartOffset];
        if (prefix.Any(o => o is not (' ' or '\t')))
        {
            return Verbatim.Print(comment, this);
        }

        this.MarkPrinted(comment);

        var lines = comment.Text.Replace("\r\n", "\n").Split('\n');
        var docs = new List<Doc> { lines[0] };
        for (var index = 1; index < lines.Length; index++)
        {
            var line = lines[index];
            if (line.Length > prefix.Length && line.StartsWith(prefix, StringComparison.Ordinal))
            {
                docs.Add(Doc.HardLine);
                docs.Add(line[prefix.Length..]);
            }
            else
            {
                docs.Add(Doc.LiteralLine);
                docs.Add(line == prefix ? string.Empty : line);
            }
        }

        return Doc.Concat(docs);
    }

    // True when the leading comments of a node are block comments on the line the node starts on,
    // so they can stay in front of it without a line break.
    internal bool HasOnlyInlineLeadingComments(Ast node)
    {
        foreach (var comment in this.GetLeadingComments(node))
        {
            if (
                IsLineComment(comment)
                || comment.StartLineNumber != node.Extent.StartLineNumber
                || comment.EndLineNumber != node.Extent.StartLineNumber
            )
            {
                return false;
            }
        }

        return true;
    }

    internal static bool IsLineComment(IScriptExtent comment)
    {
        return !comment.Text.StartsWith("<#", StringComparison.Ordinal);
    }

    private bool IsPrinted(IScriptExtent comment)
    {
        var index = this.FindFirstCommentAtOrAfter(comment.StartOffset);
        return index < this.comments.Count && this.printed[index];
    }

    private void MarkPrinted(IScriptExtent comment)
    {
        var index = this.FindFirstCommentAtOrAfter(comment.StartOffset);
        if (index < this.comments.Count)
        {
            this.printed[index] = true;
        }
    }

    private int FindFirstCommentAtOrAfter(int offset)
    {
        var low = 0;
        var high = this.comments.Count;
        while (low < high)
        {
            var middle = (low + high) / 2;
            if (this.comments[middle].StartOffset < offset)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        return low;
    }
}
