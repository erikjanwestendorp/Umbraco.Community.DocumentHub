using Umbraco.Community.DocumentHub.Sources;
using Umbraco.Community.DocumentHub.Tests.TestDoubles;

namespace Umbraco.Community.DocumentHub.Tests.Sources;

[TestFixture]
public class DocumentSourceRegistryTests
{
    [Test]
    public void TryGetSource_ResolvesByAlias_CaseInsensitive()
    {
        var fileSystem = new FileSystemFakeSource();
        var registry = new DocumentSourceRegistry([fileSystem, new AzureDevOpsFakeSource()]);

        Assert.Multiple(() =>
        {
            Assert.That(registry.TryGetSource("FileSystem", out IDocumentSource? source), Is.True);
            Assert.That(source, Is.SameAs(fileSystem));
            Assert.That(registry.Aliases, Is.EquivalentTo(new[] { "fileSystem", "azureDevOps" }));
        });
    }

    [TestCase("unknown")]
    [TestCase("")]
    [TestCase("   ")]
    public void TryGetSource_ReturnsFalse_ForUnknownOrEmptyAlias(string alias)
    {
        var registry = new DocumentSourceRegistry([new FileSystemFakeSource()]);

        Assert.That(registry.TryGetSource(alias, out IDocumentSource? source), Is.False);
        Assert.That(source, Is.Null);
    }

    [Test]
    public void Constructor_Throws_WhenAliasIsRegisteredTwice()
    {
        var exception = Assert.Throws<InvalidOperationException>(
            () => _ = new DocumentSourceRegistry([new FileSystemFakeSource(), new DuplicateFileSystemFakeSource()]));

        Assert.That(exception!.Message, Does.Contain("FILESYSTEM"));
    }

    [Test]
    public void Constructor_Throws_WhenAliasIsEmpty()
    {
        Assert.Throws<InvalidOperationException>(() => _ = new DocumentSourceRegistry([new FakeDocumentSource(" ")]));
    }
}
