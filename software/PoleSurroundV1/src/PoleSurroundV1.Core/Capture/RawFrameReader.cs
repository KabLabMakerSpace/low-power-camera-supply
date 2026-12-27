namespace PoleSurroundV1.Core.Capture;

/// <summary>Reads fixed-size raw video frames from a stream (ffmpeg's stdout).</summary>
public static class RawFrameReader
{
    /// <summary>
    /// Fills <paramref name="buffer"/> with exactly one frame. Returns false at a clean end of stream;
    /// throws <see cref="EndOfStreamException"/> if the stream stops part way through a frame.
    /// </summary>
    public static async Task<bool> ReadFrameAsync(Stream stream, byte[] buffer, CancellationToken cancellationToken)
    {
        int read = await stream.ReadAtLeastAsync(buffer, buffer.Length, throwOnEndOfStream: false, cancellationToken);
        if (read == 0)
            return false;
        if (read < buffer.Length)
            throw new EndOfStreamException($"Stream ended after {read} of {buffer.Length} frame bytes.");
        return true;
    }
}
