namespace Umbraco.Community.DocumentHub.Services;

/// <summary>
/// A read-only stream that fails with <see cref="DocumentTooLargeException"/> once more than a maximum number of bytes
/// has been read. Guards sources that cannot report the size of a document up front.
/// </summary>
internal sealed class MaxLengthStream : Stream
{
    private readonly Stream _inner;
    private readonly long _maxLength;
    private long _read;

    public MaxLengthStream(Stream inner, long maxLength)
    {
        _inner = inner;
        _maxLength = maxLength;
    }

    public override bool CanRead => true;

    public override bool CanSeek => false;

    public override bool CanWrite => false;

    public override long Length => throw new NotSupportedException();

    public override long Position
    {
        get => _read;
        set => throw new NotSupportedException();
    }

    public override int Read(byte[] buffer, int offset, int count) => Count(_inner.Read(buffer, offset, count));

    public override int Read(Span<byte> buffer) => Count(_inner.Read(buffer));

    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        => Count(await _inner.ReadAsync(buffer, cancellationToken).ConfigureAwait(false));

    public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        => ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

    public override void Flush()
    {
    }

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    public override void SetLength(long value) => throw new NotSupportedException();

    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _inner.Dispose();
        }

        base.Dispose(disposing);
    }

    public override ValueTask DisposeAsync() => _inner.DisposeAsync();

    private int Count(int read)
    {
        _read += read;
        if (_read > _maxLength)
        {
            throw new DocumentTooLargeException(_maxLength);
        }

        return read;
    }
}
