#pragma warning disable

using AwesomeAssertions;
using CSharpier.Core;
using CSharpier.Core.Xml;
using XmlNodeType = System.Xml.XmlNodeType;

namespace CSharpier.Tests;

public class RawNodeReaderTests
{
    [Test]
    [Skip("TODO 1599 make this work when keeping lines is working")]
    public void Should_Keep_Only_Whitespace()
    {
        var xml = "<JustWhitespace> </JustWhitespace>";

        var nodes = ReadAllNodes(xml);
        nodes.First().Name.Should().Be("JustWhitespace");
        nodes.First().Nodes.Count.Should().Be(1);
    }

    [Test]
    public void Should_Read_Text()
    {
        var xml = """
            <Text>text</Text>
            """;

        var nodes = ReadAllNodes(xml);
        nodes.Count.Should().Be(1);
        nodes[0].Nodes.Count.Should().Be(1);
    }

    [Test]
    public void Should_Read_Comments()
    {
        var xml = """
            <!-- comment -->
            <Root>
              <!-- comment -->
              <Element />
            </Root>
            """;

        var nodes = ReadAllNodes(xml);
        nodes.Count.Should().Be(2);
    }

    [Test]
    public void Should_Populate_Previous_And_Next()
    {
        var xml = """
            <Root>
              <First />
              <Second />
              <Third />
            </Root>
            """;

        var nodes = ReadAllNodes(xml);
        nodes.Count.Should().Be(1);
        nodes[0].Nodes.Count.Should().Be(3);
        var first = nodes[0].Nodes[0];
        var second = nodes[0].Nodes[1];
        var third = nodes[0].Nodes[2];

        first.NextNode.Should().Be(second);
        first.PreviousNode.Should().BeNull();
        second.NextNode.Should().Be(third);
        second.PreviousNode.Should().Be(first);
        third.NextNode.Should().Be(null);
        third.PreviousNode.Should().Be(second);
    }

    [Test]
    public void Should_Read_Attributes()
    {
        var xml = """
            <element one="1" two="2" />
            """;

        var nodes = ReadAllNodes(xml);

        var attributes = nodes.First().Attributes;

        attributes.Length.Should().Be(2);
        attributes[0].Name.Should().Be("one");
        attributes[0].Value.Should().Be("1");
        attributes[1].Name.Should().Be("two");
        attributes[1].Value.Should().Be("2");
    }

    [Arguments("<Element Attribute=\"x->x\"/>", "x->x")]
    [Arguments("<Element Attribute='SomeText\"'/>", "SomeText\"")]
    [Arguments("<Element Attribute=\"@('', '&#xA;')\" />", "@('', '&#xA;')")]
    [Arguments("<Element Attribute=\"@('', '&#xA;')\" />", "@('', '&#xA;')")]
    [Arguments(
        """
        <Element
          Attribute=" '$(MSBuildProjectName)' != 'Microsoft.TestCommon'
            AND '$(MSBuildProjectName)' != 'System.Net.Http.Formatting.NetCore.Test'
            AND '$(MSBuildProjectName)' != 'System.Net.Http.Formatting.NetStandard.Test' "
        />
        """,
        """
         '$(MSBuildProjectName)' != 'Microsoft.TestCommon'
            AND '$(MSBuildProjectName)' != 'System.Net.Http.Formatting.NetCore.Test'
            AND '$(MSBuildProjectName)' != 'System.Net.Http.Formatting.NetStandard.Test' 
        """
    )]
    public void Should_Read_Various_Attributes(string xml, string attributeValue)
    {
        var nodes = ReadAllNodes(xml);
        var attribute = nodes.First().Attributes.First();

        attribute.Name.Should().Be("Attribute");
        attribute.Value.Should().Be(attributeValue.Replace("\"", "&quot;"));
    }

    [Test]
    public void Should_Set_Top_Level_Whitespace()
    {
        var nodes = ReadAllNodes(
            """
            <root></root>
            """,
            XmlWhitespaceSensitivity.Ignore
        );
        nodes.First().XmlWhitespaceSensitivity.Should().Be(XmlWhitespaceSensitivity.Ignore);
    }

    [Test]
    public void Should_Override_Whitespace()
    {
        var nodes = ReadAllNodes(
            """
            <root xml:space="preserve"></root>
            """,
            XmlWhitespaceSensitivity.Ignore
        );
        nodes.First().XmlWhitespaceSensitivity.Should().Be(XmlWhitespaceSensitivity.Strict);
    }

    [Test]
    public void Should_Override_Whitespace_On_Children()
    {
        var nodes = ReadAllNodes(
            """
            <root xml:space="preserve">
                <child />
            </root>
            """,
            XmlWhitespaceSensitivity.Ignore
        );
        nodes
            .First()
            .Nodes.First(o => o.Name == "child")
            .XmlWhitespaceSensitivity.Should()
            .Be(XmlWhitespaceSensitivity.Strict);
    }

    [Test]
    public void Should_Override_Whitespace_On_Children2()
    {
        var nodes = ReadAllNodes(
            """
            <root xml:space="preserve">
                <child>
                    <grandChild xml:space="default" />
                </child>
            </root>
            """,
            XmlWhitespaceSensitivity.Ignore
        );
        nodes
            .First()
            .Nodes.First(o => o.Name == "child")
            .Nodes.First(o => o.Name == "grandChild")
            .XmlWhitespaceSensitivity.Should()
            .Be(XmlWhitespaceSensitivity.Ignore);
    }

    [Test]
    public void Should_Restore_Whitespace_After_Element_With_XmlSpace()
    {
        var nodes = ReadAllNodes(
            """
            <root>
                <child xml:space="preserve" />
                <sibling />
            </root>
            """,
            XmlWhitespaceSensitivity.Ignore
        );
        nodes
            .First()
            .Nodes[1]
            .XmlWhitespaceSensitivity.Should()
            .Be(XmlWhitespaceSensitivity.Ignore);
    }

    [Test]
    public void Should_Set_HasLeadingWhitespace()
    {
        var nodes = ReadAllNodes(
            """
            <root><first /> <second /><third />
            <fourth /></root>
            """
        );

        var children = nodes.First().Nodes;
        children[0].HasLeadingWhitespace.Should().BeFalse();
        children[1].HasLeadingWhitespace.Should().BeTrue();
        children[2].HasLeadingWhitespace.Should().BeFalse();
        children[3].HasLeadingWhitespace.Should().BeTrue();
    }

    [Test]
    public void Should_Restore_Default_Whitespace_With_XmlSpace_Default()
    {
        var nodes = ReadAllNodes(
            """
            <root xml:space="default"></root>
            """,
            XmlWhitespaceSensitivity.Strict
        );
        nodes.First().XmlWhitespaceSensitivity.Should().Be(XmlWhitespaceSensitivity.Strict);
    }

    [Test]
    public void Should_Keep_Whitespace_Between_Elements_When_Preserving()
    {
        var nodes = ReadAllNodes(
            """
            <root xml:space="preserve"><first />   <second /></root>
            """,
            XmlWhitespaceSensitivity.Ignore
        );

        var children = nodes.First().Nodes;
        children.Count.Should().Be(3);
        children[1].NodeType.Should().Be(XmlNodeType.Text);
        children[1].Value.Should().Be("   ");
    }

    [Test]
    [Arguments("<")]
    [Arguments("<Root></Root><")]
    [Arguments("<!")]
    [Arguments("<Root><!A></Root>")]
    [Arguments("<Root /><!--")]
    [Arguments("<![CDATA[")]
    [Arguments("<!DOCTYPE")]
    public async Task Should_Throw_For_Incomplete_Markup(string xml)
    {
        var read = () => Task.Run(() => ReadAllNodes(xml)).WaitAsync(TimeSpan.FromSeconds(10));

        await read.Should().ThrowAsync<System.Xml.XmlException>();
    }

    private static List<RawNode> ReadAllNodes(
        string xml,
        XmlWhitespaceSensitivity xmlWhitespaceSensitivity = XmlWhitespaceSensitivity.Strict
    )
    {
        return RawNodeReader
            .ParseXml(xml, Environment.NewLine, xmlWhitespaceSensitivity)
            .rawNode.Nodes;
    }
}
