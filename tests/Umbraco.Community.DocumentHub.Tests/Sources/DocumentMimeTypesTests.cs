using Umbraco.Community.DocumentHub.Sources;

namespace Umbraco.Community.DocumentHub.Tests.Sources;

[TestFixture]
public class DocumentMimeTypesTests
{
    [TestCase("release-1.0.md", DocumentMimeTypes.Markdown)]
    [TestCase("guide.MARKDOWN", DocumentMimeTypes.Markdown)]
    [TestCase("manual.pdf", DocumentMimeTypes.Pdf)]
    [TestCase("notes.txt", DocumentMimeTypes.PlainText)]
    [TestCase("screen.png", DocumentMimeTypes.Png)]
    [TestCase("photo.JPG", DocumentMimeTypes.Jpeg)]
    [TestCase("photo.jpeg", DocumentMimeTypes.Jpeg)]
    [TestCase("anim.gif", DocumentMimeTypes.Gif)]
    [TestCase("image.webp", DocumentMimeTypes.WebP)]
    [TestCase("drawing.svg", DocumentMimeTypes.Unknown)]
    [TestCase("report.docx", DocumentMimeTypes.Unknown)]
    [TestCase("LICENSE", DocumentMimeTypes.Unknown)]
    public void GetMimeType_MapsKnownExtensions(string fileName, string expected)
    {
        Assert.That(DocumentMimeTypes.GetMimeType(fileName), Is.EqualTo(expected));
    }
}
