using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using CSharpier.Core.Utilities;

namespace CSharpier.Core.Xml;

internal
#if !NETSTANDARD2_0
partial
#endif
class RawNodeReader
{
    private readonly string normalizedXml;
    private readonly string lineEnding;
    private readonly XmlWhitespaceSensitivity defaultXmlWhitespaceSensitivity;
    private XmlWhitespaceSensitivity currentXmlWhitespaceSensitivity;
    private bool isWhitespacePreserved;
    private bool hasLeadingWhitespace;
    private int position;
    private readonly Stack<RawNode> elementStack = new();

#if !NETSTANDARD2_0
    [GeneratedRegex("^ csharpier-ignore ($|- )")]
    private static partial Regex IgnoreRegexGenerator();

    [GeneratedRegex("^ csharpier-ignore-start ($|- )")]
    private static partial Regex IgnoreStartRegexGenerator();

    [GeneratedRegex("^ csharpier-ignore-end ($|- )")]
    private static partial Regex IgnoreEndRegexGenerator();

    [GeneratedRegex(@"\r\n|\n|\r")]
    private static partial Regex NewlineRegexGenerator();

    private static readonly Regex IgnoreRegex = IgnoreRegexGenerator();
    private static readonly Regex IgnoreStartRegex = IgnoreStartRegexGenerator();
    private static readonly Regex IgnoreEndRegex = IgnoreEndRegexGenerator();
    private static readonly Regex NewlineRegex = NewlineRegexGenerator();
#else
    private static readonly Regex IgnoreRegex = new(
        "^ csharpier-ignore ($|- )",
        RegexOptions.Compiled
    );
    private static readonly Regex IgnoreStartRegex = new(
        "^ csharpier-ignore-start ($|- )",
        RegexOptions.Compiled
    );
    private static readonly Regex IgnoreEndRegex = new(
        "^ csharpier-ignore-end ($|- )",
        RegexOptions.Compiled
    );
    private static readonly Regex NewlineRegex = new(@"\r\n|\n|\r", RegexOptions.Compiled);
#endif

    private RawNodeReader(
        string xml,
        string lineEnding,
        XmlWhitespaceSensitivity xmlWhitespaceSensitivity
    )
    {
        this.normalizedXml = xml.Contains('\r') ? NewlineRegex.Replace(xml, "\n") : xml;
        this.lineEnding = lineEnding;
        this.defaultXmlWhitespaceSensitivity = xmlWhitespaceSensitivity;
        this.currentXmlWhitespaceSensitivity = xmlWhitespaceSensitivity;
    }

    public static (RawNode rawNode, string normalizedXml) ParseXml(
        string originalXml,
        string lineEnding,
        XmlWhitespaceSensitivity xmlWhitespaceSensitivity
    )
    {
        var reader = new RawNodeReader(originalXml, lineEnding, xmlWhitespaceSensitivity);
        return reader.ParseXml();
    }

    private (RawNode rawNode, string normalizedXml) ParseXml()
    {
        var rootNode = new RawNode
        {
            NodeType = XmlNodeType.Document,
            XmlWhitespaceSensitivity = this.currentXmlWhitespaceSensitivity,
        };
        this.elementStack.Push(rootNode);
        while (this.position < this.normalizedXml.Length)
        {
            var newLines = 0;
            var positionBeforeWhitespace = this.position;
            while (
                this.position < this.normalizedXml.Length
                && char.IsWhiteSpace(this.normalizedXml[this.position])
            )
            {
                if (this.normalizedXml[this.position] == '\n')
                {
                    newLines++;
                }
                this.position++;
            }

            this.hasLeadingWhitespace = this.position != positionBeforeWhitespace;

            if (
                this.isWhitespacePreserved
                && this.hasLeadingWhitespace
                && this.elementStack.Peek().NodeType is XmlNodeType.Element
                && this.position < this.normalizedXml.Length
                && this.normalizedXml[this.position] == '<'
            )
            {
                // ParseText picks up whitespace that runs into text, this covers the rest of it
                this.AddNode(
                    new RawNode
                    {
                        NodeType = XmlNodeType.Text,
                        Value = this.normalizedXml[positionBeforeWhitespace..this.position]
                            .Replace("\n", this.lineEnding),
                        XmlWhitespaceSensitivity = this.currentXmlWhitespaceSensitivity,
                        HasLeadingWhitespace = this.hasLeadingWhitespace,
                        IsWhitespacePreserved = true,
                    }
                );
            }
            else if (newLines > 1)
            {
                // this is a bit of a hack and doesn't actually represent the whitespace from the original xml
                // we turn all whitespace into a single new line if it has more than a single newline in it
                // then we remove the leading/trailing whitespace nodes from a nodes child nodes before sending it to printing
                // then during printing when we find this we add a new line
                this.AddNode(
                    new RawNode
                    {
                        NodeType = XmlNodeType.Whitespace,
                        Value = "\n",
                        XmlWhitespaceSensitivity = this.currentXmlWhitespaceSensitivity,
                        HasLeadingWhitespace = this.hasLeadingWhitespace,
                    }
                );
            }

            this.SkipWhitespace();
            if (this.position >= this.normalizedXml.Length)
            {
                break;
            }

            if (this.normalizedXml[this.position] == '<')
            {
                this.ParseTag();
            }
            else
            {
                if (rootNode.Nodes.Count == 0)
                {
                    throw new XmlException("There do not appear to be any root nodes");
                }
                this.ParseText();
            }
        }

        return (rootNode, this.normalizedXml);
    }

    private void SkipWhitespace()
    {
        while (
            this.position < this.normalizedXml.Length
            && char.IsWhiteSpace(this.normalizedXml[this.position])
        )
        {
            this.position++;
        }
    }

    private void ParseTag()
    {
        if (this.position + 1 >= this.normalizedXml.Length)
        {
            throw new XmlException("Unexpected end of file after '<'");
        }

        if (this.normalizedXml[this.position + 1] == '!')
        {
            if (
                this.position + 4 < this.normalizedXml.Length
                && string.CompareOrdinal(this.normalizedXml, this.position, "<!--", 0, 4) == 0
            )
            {
                this.ParseComment();
            }
            else if (
                this.position + 9 < this.normalizedXml.Length
                && string.CompareOrdinal(this.normalizedXml, this.position, "<![CDATA[", 0, 9) == 0
            )
            {
                this.ParseCData();
            }
            else if (
                this.position + 9 < this.normalizedXml.Length
                && string.CompareOrdinal(this.normalizedXml, this.position, "<!DOCTYPE", 0, 9) == 0
            )
            {
                this.ParseDocType();
            }
            else
            {
                throw new XmlException("Unexpected markup starting with '<!'");
            }
        }
        else if (this.normalizedXml[this.position + 1] == '?')
        {
            this.ParseProcessingInstruction();
        }
        else if (this.normalizedXml[this.position + 1] == '/')
        {
            this.ParseEndElement();
        }
        else
        {
            this.ParseStartElement();
        }
    }

    private void ParseComment()
    {
        this.position += 4; // Skip "<!--"

        var actualContent = this.ReadUntil("-->");

        var node = new RawNode
        {
            NodeType = XmlNodeType.Comment,
            Value = $"<!--{actualContent}-->",
            XmlWhitespaceSensitivity = this.currentXmlWhitespaceSensitivity,
            HasLeadingWhitespace = this.hasLeadingWhitespace,
            CSharpierIgnoreType = GetCSharpierIgnoreType(actualContent),
        };

        this.AddNode(node);
    }

    private void ParseCData()
    {
        this.position += 9; // Skip "<![CDATA["

        var content = this.ReadUntil("]]>");

        var node = new RawNode
        {
            NodeType = XmlNodeType.CDATA,
            Value = $"<![CDATA[{content}]]>",
            XmlWhitespaceSensitivity = this.currentXmlWhitespaceSensitivity,
            HasLeadingWhitespace = this.hasLeadingWhitespace,
        };

        this.AddNode(node);
    }

    private void ParseProcessingInstruction()
    {
        this.position += 2; // Skip "<?"

        var name = this.ReadName();
        this.SkipWhitespace();

        var content = this.ReadUntil("?>");

        var node = new RawNode
        {
            Name = name,
            NodeType = XmlNodeType.ProcessingInstruction,
            Value = $"<?{name} {content}?>",
            XmlWhitespaceSensitivity = this.currentXmlWhitespaceSensitivity,
            HasLeadingWhitespace = this.hasLeadingWhitespace,
        };

        this.AddNode(node);
    }

    private void ParseEndElement()
    {
        this.position += 2; // Skip "</"

        this.ReadName();
        this.SkipToChar('>');

        if (this.elementStack.Count <= 0)
        {
            return;
        }

        var element = this.elementStack.Pop();
        element.EndPosition = this.position;
        if (this.elementStack.Count > 0)
        {
            var parent = this.elementStack.Peek();
            this.currentXmlWhitespaceSensitivity = parent.XmlWhitespaceSensitivity;
            this.isWhitespacePreserved = parent.IsWhitespacePreserved;
        }
        // we don't want to keep around any leading or trailing newlines in an elements children
        // it is easier to remove them here instead of dealing with it in the printer
        for (var x = element.Nodes.Count - 1; x >= 0; x--)
        {
            if (
                (x == element.Nodes.Count - 1 || x == 0)
                && element.Nodes[x].NodeType is XmlNodeType.Whitespace
            )
            {
                element.Nodes.RemoveAt(x);
            }
        }

        for (var x = 0; x < element.Nodes.Count; x++)
        {
            if (x > 0)
            {
                element.Nodes[x - 1].NextNode = element.Nodes[x];
                element.Nodes[x].PreviousNode = element.Nodes[x - 1];
            }

            if (x == element.Nodes.Count - 2)
            {
                element.Nodes[x].NextNode = element.Nodes[x + 1];
                element.Nodes[x + 1].PreviousNode = element.Nodes[x];
            }
        }
    }

    private void ParseStartElement()
    {
        var originalPosition = this.position;
        while (
            originalPosition > 0 && this.normalizedXml[originalPosition - 1] is ' ' or '\n' or '\r'
        )
        {
            originalPosition--;
        }

        this.position++; // Skip "<"

        var name = this.ReadName();
        var attributes = this.ParseAttributes();

        var isEmpty = false;
        if (this.position < this.normalizedXml.Length && this.normalizedXml[this.position] == '/')
        {
            isEmpty = true;
            this.position++;
        }

        this.SkipToChar('>');

        var xmlWhitespaceSensitivity = this.currentXmlWhitespaceSensitivity;
        var whitespaceIsPreserved = this.isWhitespacePreserved;

        var spaceAttribute = attributes.FirstOrDefault(o => o.Name == "xml:space");
        if (spaceAttribute != null)
        {
            whitespaceIsPreserved = spaceAttribute.Value == "preserve";
            xmlWhitespaceSensitivity = whitespaceIsPreserved
                ? XmlWhitespaceSensitivity.Strict
                : this.defaultXmlWhitespaceSensitivity;
        }

        var node = new RawNode
        {
            Name = name,
            NodeType = XmlNodeType.Element,
            IsEmpty = isEmpty,
            Attributes = attributes.ToArray(),
            XmlWhitespaceSensitivity = xmlWhitespaceSensitivity,
            HasLeadingWhitespace = this.hasLeadingWhitespace,
            IsWhitespacePreserved = whitespaceIsPreserved,
            StartPosition = originalPosition,
            EndPosition = this.position, // set to the end of the start tag which is correct for empty elements and will be adjusted later for non-empty
        };

        this.AddNode(node);

        if (!isEmpty)
        {
            this.elementStack.Push(node);
            this.currentXmlWhitespaceSensitivity = xmlWhitespaceSensitivity;
            this.isWhitespacePreserved = whitespaceIsPreserved;
        }
    }

    private void ParseText()
    {
        var content = new StringBuilder();
        // we skip all whitespace in the main read, so for parsing text go backwards until we find the actual start
        while (this.position >= 0 && this.normalizedXml[this.position - 1] != '>')
        {
            this.position--;
        }

        while (
            this.position < this.normalizedXml.Length && this.normalizedXml[this.position] != '<'
        )
        {
            if (this.normalizedXml[this.position] == '\n')
            {
                content.Append(this.lineEnding);
            }
            else
            {
                content.Append(this.normalizedXml[this.position]);
            }
            this.position++;
        }

        var text = content.ToString();
        if (string.IsNullOrEmpty(text))
        {
            return;
        }
        var node = new RawNode
        {
            NodeType = XmlNodeType.Text,
            Value = text,
            XmlWhitespaceSensitivity = this.currentXmlWhitespaceSensitivity,
            HasLeadingWhitespace = this.hasLeadingWhitespace,
            IsWhitespacePreserved = this.isWhitespacePreserved,
        };

        this.AddNode(node);
    }

    private List<RawAttribute> ParseAttributes()
    {
        var attributes = new List<RawAttribute>();

        while (this.position < this.normalizedXml.Length)
        {
            this.SkipWhitespace();
            if (
                this.position >= this.normalizedXml.Length
                || this.normalizedXml[this.position] == '>'
                || this.normalizedXml[this.position] == '/'
            )
            {
                break;
            }

            var attrName = this.ReadName();
            this.SkipWhitespace();

            if (
                this.position < this.normalizedXml.Length
                && this.normalizedXml[this.position] == '='
            )
            {
                this.position++;
                this.SkipWhitespace();

                var attrValue = this.ReadQuotedValue();
                attributes.Add(
                    new RawAttribute { Name = attrName, Value = attrValue.Replace("\"", "&quot;") }
                );
            }
            else
            {
                throw new XmlException("Cannot find next attribute");
            }
        }

        return attributes;
    }

    private string ReadName()
    {
        var start = this.position;
        while (
            this.position < this.normalizedXml.Length
            && (
                char.IsLetterOrDigit(this.normalizedXml[this.position])
                || this.normalizedXml[this.position] is '_' or ':' or '-' or '.'
            )
        )
        {
            this.position++;
        }

        return this.normalizedXml[start..this.position];
    }

    private string ReadUntil(string terminator)
    {
        var terminatorIndex = this.normalizedXml.IndexOf(
            terminator,
            this.position,
            StringComparison.Ordinal
        );

        // with no terminator present, stop at the last position one could have started at, which
        // is where the character at a time version this replaced left off
        var contentEnd =
            terminatorIndex >= 0
                ? terminatorIndex
                : Math.Max(this.position, this.normalizedXml.Length - terminator.Length + 1);

        var content = new StringBuilder(contentEnd - this.position);
        var start = this.position;
        while (start < contentEnd)
        {
            var newLine = this.normalizedXml.IndexOf('\n', start, contentEnd - start);
            if (newLine < 0)
            {
                content.Append(this.normalizedXml, start, contentEnd - start);
                break;
            }

            content.Append(this.normalizedXml, start, newLine - start);
            content.Append(this.lineEnding);
            start = newLine + 1;
        }

        this.position = terminatorIndex >= 0 ? terminatorIndex + terminator.Length : contentEnd;

        return content.ToString();
    }

    private static CSharpierIgnoreType GetCSharpierIgnoreType(string comment)
    {
        // all three patterns require this prefix, and testing it is far cheaper than running them
        if (!comment.StartsWith(" csharpier-", StringComparison.Ordinal))
        {
            return CSharpierIgnoreType.None;
        }

        return IgnoreRegex.IsMatch(comment) ? CSharpierIgnoreType.Ignore
            : IgnoreStartRegex.IsMatch(comment) ? CSharpierIgnoreType.IgnoreStart
            : IgnoreEndRegex.IsMatch(comment) ? CSharpierIgnoreType.IgnoreEnd
            : CSharpierIgnoreType.None;
    }

    private string ReadQuotedValue()
    {
        if (this.position >= this.normalizedXml.Length)
        {
            return string.Empty;
        }

        var quote = this.normalizedXml[this.position];
        if (quote is not ('"' or '\''))
        {
            return string.Empty;
        }

        this.position++; // Skip opening quote

        var value = new StringBuilder();
        while (
            this.position < this.normalizedXml.Length && this.normalizedXml[this.position] != quote
        )
        {
            if (this.normalizedXml[this.position] == '\n')
            {
                value.Append(this.lineEnding);
            }
            else
            {
                value.Append(this.normalizedXml[this.position]);
            }
            this.position++;
        }

        if (this.position < this.normalizedXml.Length)
        {
            this.position++; // Skip closing quote
        }

        return value.ToString();
    }

    private void SkipToChar(char target)
    {
        while (
            this.position < this.normalizedXml.Length && this.normalizedXml[this.position] != target
        )
        {
            this.position++;
        }

        if (this.position < this.normalizedXml.Length)
        {
            this.position++; // Skip the target character
        }
    }

    private void AddNode(RawNode node)
    {
        if (this.elementStack.Count > 0)
        {
            var parent = this.elementStack.Peek();
            node.Parent = parent;
            parent.Nodes.Add(node);
        }
    }

    private void ParseDocType()
    {
        this.position += 9; // Skip "<!DOCTYPE"

        var content = new StringBuilder();
        content.Append("<!DOCTYPE");

        var bracketCount = 0;
        var inQuotes = false;
        var quoteChar = '\0';

        while (this.position < this.normalizedXml.Length)
        {
            var ch = this.normalizedXml[this.position];

            if (!inQuotes)
            {
                if (ch is '"' or '\'')
                {
                    inQuotes = true;
                    quoteChar = ch;
                }
                else if (ch == '[')
                {
                    bracketCount++;
                }
                else if (ch == ']')
                {
                    bracketCount--;
                }
                else if (ch == '>' && bracketCount == 0)
                {
                    content.Append(ch);
                    this.position++;
                    break;
                }
            }
            else if (ch == quoteChar)
            {
                inQuotes = false;
                quoteChar = '\0';
            }

            if (ch == '\n')
            {
                content.Append(this.lineEnding);
            }
            else
            {
                content.Append(ch);
            }
            this.position++;
        }

        var node = new RawNode
        {
            NodeType = XmlNodeType.DocumentType,
            Value = content.ToString(),
            XmlWhitespaceSensitivity = this.currentXmlWhitespaceSensitivity,
        };

        this.AddNode(node);
    }
}
