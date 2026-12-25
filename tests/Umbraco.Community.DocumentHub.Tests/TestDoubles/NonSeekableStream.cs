namespace Umbraco.Community.DocumentHub.Tests.TestDoubles;

/// <summary>A read-only, non-seekable stream, like a network response.</summary>
internal sealed class NonSeekableStream(byte[] content) : MemoryStream(content)
{
    public override bool CanSeek => false;

    public override long Length => throw new NotSupportedException();
}
