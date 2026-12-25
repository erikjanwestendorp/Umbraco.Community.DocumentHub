using Umbraco.Community.DocumentHub.Configuration;
using Umbraco.Community.DocumentHub.Services;
using Umbraco.Community.DocumentHub.Sources;
using Umbraco.Community.DocumentHub.Tests.TestDoubles;

namespace Umbraco.Community.DocumentHub.Tests.Services;

[TestFixture]
public class DocumentSorterTests
{
    private static readonly DateTimeOffset January = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset June = new(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);

    private static readonly DocumentMetadata[] Documents =
    [
        RecordingDocumentSource.Document("b.md", June, "beta") with { Size = 300 },
        RecordingDocumentSource.Document("a.md", null, "Alpha") with { Size = 100 },
        RecordingDocumentSource.Document("c.md", January, "charlie"),
        RecordingDocumentSource.Document("a2.md", June, "alpha") with { Size = 100 },
    ];

    [TestCase(DocumentSortField.Name, DocumentSortDirection.Ascending, new[] { "a.md", "a2.md", "b.md", "c.md" })]
    [TestCase(DocumentSortField.Name, DocumentSortDirection.Descending, new[] { "c.md", "b.md", "a.md", "a2.md" })]
    [TestCase(DocumentSortField.Modified, DocumentSortDirection.Ascending, new[] { "c.md", "a2.md", "b.md", "a.md" })]
    [TestCase(DocumentSortField.Modified, DocumentSortDirection.Descending, new[] { "a2.md", "b.md", "c.md", "a.md" })]
    [TestCase(DocumentSortField.FileName, DocumentSortDirection.Ascending, new[] { "a.md", "a2.md", "b.md", "c.md" })]
    [TestCase(DocumentSortField.FileName, DocumentSortDirection.Descending, new[] { "c.md", "b.md", "a2.md", "a.md" })]
    [TestCase(DocumentSortField.Size, DocumentSortDirection.Ascending, new[] { "a.md", "a2.md", "b.md", "c.md" })]
    [TestCase(DocumentSortField.Size, DocumentSortDirection.Descending, new[] { "b.md", "a.md", "a2.md", "c.md" })]
    public void Sort_IsDeterministic_WithMissingValuesLast(DocumentSortField sortBy, DocumentSortDirection direction, string[] expected)
    {
        IReadOnlyList<DocumentMetadata> sorted = DocumentSorter.Sort(Documents, sortBy, direction);

        Assert.That(sorted.Select(document => document.Id), Is.EqualTo(expected));
    }
}
