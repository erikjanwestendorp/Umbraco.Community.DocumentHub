namespace Umbraco.Community.DocumentHub.Configuration;

/// <summary>
/// The fields documents can be sorted on.
/// </summary>
public enum DocumentSortField
{
    /// <summary>Sort on display name.</summary>
    Name,

    /// <summary>Sort on last modified date.</summary>
    Modified,

    /// <summary>Sort on file name.</summary>
    FileName,

    /// <summary>Sort on file size.</summary>
    Size,
}
