using Umbraco.Community.DocumentHub.Services;
using Umbraco.Community.DocumentHub.Sources;
using Umbraco.Community.DocumentHub.Tests.TestDoubles;

namespace Umbraco.Community.DocumentHub.Tests.Services;

[TestFixture]
public class DocumentFilterTests
{
    private static readonly DocumentMetadata[] Documents =
    [
        RecordingDocumentSource.Document("getting-started.md", displayName: "Getting started"),
        RecordingDocumentSource.Document("advanced/media.md", displayName: "Working with media") with { FileName = "media.md" },
        RecordingDocumentSource.Document("quick-reference.pdf", displayName: "Quick reference"),
    ];

    [TestCase(null, new[] { "getting-started.md", "advanced/media.md", "quick-reference.pdf" })]
    [TestCase("   ", new[] { "getting-started.md", "advanced/media.md", "quick-reference.pdf" })]
    [TestCase("STARTED", new[] { "getting-started.md" })]
    [TestCase(" with ", new[] { "advanced/media.md" })]
    [TestCase(".pdf", new[] { "quick-reference.pdf" })]
    [TestCase("advanced", new string[0])]
    [TestCase("nothing", new string[0])]
    public void Apply_MatchesDisplayNameOrFileName_IgnoringCase(string? filter, string[] expected)
    {
        IEnumerable<DocumentMetadata> filtered = DocumentFilter.Apply(Documents, filter);

        Assert.That(filtered.Select(document => document.Id), Is.EqualTo(expected));
    }
}
