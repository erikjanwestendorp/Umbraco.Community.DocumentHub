using Umbraco.Community.DocumentHub.Configuration;
using Umbraco.Community.DocumentHub.Sources;

namespace Umbraco.Community.DocumentHub.Tests.Sources;

[TestFixture]
public class DocumentSourceContextTests
{
    [TestCase("notes.md", true)]
    [TestCase("NOTES.MD", true)]
    [TestCase("guide.pdf", true)]
    [TestCase("guide.docx", false)]
    [TestCase("README", false)]
    [TestCase("archive.md.zip", false)]
    public void IsAllowedFileExtension_UsesNormalizedAllowList(string fileName, bool expected)
    {
        var context = new DocumentSourceContext("guides", new Dictionary<string, string?>(), [".md", "pdf "]);

        Assert.That(context.IsAllowedFileExtension(fileName), Is.EqualTo(expected));
    }

    [Test]
    public void GetSettings_BindsToTypedSettings_CaseInsensitive()
    {
        var context = new DocumentSourceContext(
            "releaseNotes",
            new Dictionary<string, string?> { ["organization"] = "org", ["Branch"] = "main", ["MaxDepth"] = "3" },
            [".md"]);

        SampleSettings settings = context.GetSettings<SampleSettings>();

        Assert.Multiple(() =>
        {
            Assert.That(settings.Organization, Is.EqualTo("org"));
            Assert.That(settings.Branch, Is.EqualTo("main"));
            Assert.That(settings.MaxDepth, Is.EqualTo(3));
            Assert.That(context.Settings["BRANCH"], Is.EqualTo("main"));
        });
    }

    [Test]
    public void From_CopiesCollectionOptions()
    {
        var collection = new DocumentCollectionOptions
        {
            Alias = "userGuides",
            Source = "fileSystem",
            Settings = { ["Path"] = "Documentation/UserGuides" },
            FileExtensions = [".md", ".pdf"],
        };

        DocumentSourceContext context = DocumentSourceContext.From(collection);

        Assert.Multiple(() =>
        {
            Assert.That(context.CollectionAlias, Is.EqualTo("userGuides"));
            Assert.That(context.Settings["path"], Is.EqualTo("Documentation/UserGuides"));
            Assert.That(context.FileExtensions, Is.EquivalentTo(new[] { ".md", ".pdf" }));
        });
    }

    private sealed class SampleSettings
    {
        public string? Organization { get; set; }

        public string Branch { get; set; } = "develop";

        public int MaxDepth { get; set; }
    }
}
