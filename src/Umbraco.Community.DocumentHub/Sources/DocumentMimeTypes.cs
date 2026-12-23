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

    /// <summary>MIME type for PNG images.</summary>
    public const string Png = "image/png";

    /// <summary>MIME type for JPEG images.</summary>
    public const string Jpeg = "image/jpeg";

    /// <summary>MIME type for GIF images.</summary>
    public const string Gif = "image/gif";

    /// <summary>MIME type for WebP images.</summary>
    public const string WebP = "image/webp";

    /// <summary>MIME type used when the format is unknown.</summary>
    public const string Unknown = "application/octet-stream";

    private static readonly Dictionary<string, string> MimeTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".md"] = Markdown,
        [".markdown"] = Markdown,
        [".pdf"] = Pdf,
        [".txt"] = PlainText,
        // Raster images, so Markdown documents can show images stored next to them. SVG is deliberately
        // not mapped: it can contain script, so it is served as an unknown (download only) type.
        [".png"] = Png,
        [".jpg"] = Jpeg,
        [".jpeg"] = Jpeg,
        [".gif"] = Gif,
        [".webp"] = WebP,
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
