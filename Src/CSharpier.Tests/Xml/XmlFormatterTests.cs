using AwesomeAssertions;
using CSharpier.Core;
using CSharpier.Core.Xml;

namespace CSharpier.Tests.Xml;

internal sealed class XmlFormatterTests
{
    [Test]
    [Arguments("<")]
    [Arguments("<Root></Root><")]
    [Arguments("<!")]
    [Arguments("<Root><!A></Root>")]
    [Arguments("<Root /><!--")]
    [Arguments("<![CDATA[")]
    [Arguments("<!DOCTYPE")]
    public async Task Should_Return_Error_For_Incomplete_Markup(string xml)
    {
        var result = await Task.Run(() => XmlFormatter.Format(xml))
            .WaitAsync(TimeSpan.FromSeconds(10));

        result.Code.Should().Be(xml);
        result.ErrorDiagnostics.Should().NotBeEmpty();
    }

    [Test]
    public async Task Should_Return_Failure_For_Deeply_Nested_Elements()
    {
        var xml =
            string.Concat(Enumerable.Repeat("<A>", 100_000))
            + string.Concat(Enumerable.Repeat("</A>", 100_000));

        var result = await XmlFormatter.FormatAsync(
            xml,
            new PrinterOptions(Formatter.XML, XmlWhitespaceSensitivity.Strict)
        );

        result.FailureMessage.Should().NotBeEmpty();
    }
}
