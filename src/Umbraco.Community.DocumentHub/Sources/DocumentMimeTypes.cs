namespace Umbraco.Community.DocumentHub.Sources;

/// <summary>
/// Maps file extensions to MIME types for the document formats DocumentHub knows about.
/// </summary>
public static class DocumentMimeTypes
{
    /// <summary>MIME type for Markdown documents.</summary>
    public const string Markdown = "text/markdown";

    /// <summary>MIME type for PDF documents.</summary>
    public const string Pdf = "application/pdf";

    /// <summary>MIME type for plain text documents.</summary>
    public const string PlainText = "text/plain";

    /// <summary>MIME type used when the format is unknown.</summary>
    public const string Unknown = "application/octet-stream";

    private static readonly Dictionary<string, string> MimeTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".md"] = Markdown,
        [".markdown"] = Markdown,
        [".pdf"] = Pdf,
        [".txt"] = PlainText,
    };

    /// <summary>
    /// Gets the MIME type for a file name based on its extension.
    /// </summary>
    /// <param name="fileName">The file name.</param>
    /// <returns>The MIME type, or <see cref="Unknown"/> when the extension is not recognized.</returns>
    public static string GetMimeType(string fileName)
    {
        string extension = Path.GetExtension(fileName);
        return MimeTypes.TryGetValue(extension, out string? mimeType) ? mimeType : Unknown;
    }
}
