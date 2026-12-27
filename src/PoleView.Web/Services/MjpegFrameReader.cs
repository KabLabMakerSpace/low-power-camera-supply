namespace PoleView.Web.Services;

/// <summary>
/// Extracts discrete JPEG images (SOI 0xFF 0xD8 ... EOI 0xFF 0xD9) from any continuous byte stream,
/// such as an HTTP multipart/x-mixed-replace MJPEG stream or an FFmpeg image2pipe stdout stream.
/// </summary>
public static class MjpegFrameReader
{
    public const int DefaultMaxFrameBytes = 8 * 1024 * 1024; // 8 MB safety cap per frame

    public static async IAsyncEnumerable<byte[]> ReadFramesAsync(
        Stream stream,
        int maxFrameBytes = DefaultMaxFrameBytes,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        byte[] readBuffer = new byte[16 * 1024];
        using var frameBuffer = new MemoryStream(64 * 1024);

        bool inFrame = false;
        int prevByte = -1;

        while (!cancellationToken.IsCancellationRequested)
        {
            int bytesRead = await stream.ReadAsync(readBuffer.AsMemory(0, readBuffer.Length), cancellationToken);
            if (bytesRead == 0)
            {
                yield break;
            }

            for (int i = 0; i < bytesRead; i++)
            {
                byte current = readBuffer[i];

                if (!inFrame)
                {
                    if (prevByte == 0xFF && current == 0xD8)
                    {
                        inFrame = true;
                        frameBuffer.SetLength(0);
                        frameBuffer.WriteByte(0xFF);
                        frameBuffer.WriteByte(0xD8);
                    }
                }
                else
                {
                    frameBuffer.WriteByte(current);

                    if (frameBuffer.Length > maxFrameBytes)
                    {
                        // Guard against malformed streams without an EOI marker.
                        inFrame = false;
                        frameBuffer.SetLength(0);
                    }
                    else if (prevByte == 0xFF && current == 0xD9)
                    {
                        byte[] jpeg = frameBuffer.ToArray();
                        inFrame = false;
                        frameBuffer.SetLength(0);
                        prevByte = -1;
                        yield return jpeg;
                        continue;
                    }
                }

                prevByte = current;
            }
        }
    }
}
