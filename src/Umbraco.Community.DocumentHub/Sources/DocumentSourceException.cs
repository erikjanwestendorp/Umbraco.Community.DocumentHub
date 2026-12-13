namespace Umbraco.Community.DocumentHub.Sources;

/// <summary>
/// Thrown by a document source when it cannot serve a collection, for example because of invalid settings or an upstream failure.
/// </summary>
/// <remarks>
/// The message is meant for logs and administrators. Do not include secrets, and do not show it unfiltered to backoffice users.
/// </remarks>
public sealed class DocumentSourceException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DocumentSourceException"/> class.
    /// </summary>
    /// <param name="message">The error message.</param>
    /// <param name="innerException">The underlying exception, if any.</param>
    public DocumentSourceException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}
