namespace PoleSurroundV1.Core.Imaging;

/// <summary>A packed 24-bit RGB image (3 bytes per pixel, rows top to bottom, no padding).</summary>
public sealed class RgbFrame
{
    public int Width { get; }
    public int Height { get; }
    public byte[] Data { get; }

    /// <summary>Increases with every new frame from the same source.</summary>
    public long Sequence { get; set; }

    public DateTimeOffset Timestamp { get; set; }

    public RgbFrame(int width, int height)
        : this(width, height, new byte[checked(width * height * 3)])
    {
    }

    public RgbFrame(int width, int height, byte[] data)
    {
        if (width <= 0 || height <= 0)
            throw new ArgumentOutOfRangeException(nameof(width), "Frame size must be positive.");
        if (data.Length != width * height * 3)
            throw new ArgumentException($"Expected {width * height * 3} bytes, got {data.Length}.", nameof(data));
        Width = width;
        Height = height;
        Data = data;
    }

    public int ByteCount => Data.Length;

    public RgbFrame Clone() =>
        new(Width, Height, (byte[])Data.Clone()) { Sequence = Sequence, Timestamp = Timestamp };

    public (byte R, byte G, byte B) GetPixel(int x, int y)
    {
        int i = (y * Width + x) * 3;
        return (Data[i], Data[i + 1], Data[i + 2]);
    }

    public void SetPixel(int x, int y, byte r, byte g, byte b)
    {
        int i = (y * Width + x) * 3;
        Data[i] = r;
        Data[i + 1] = g;
        Data[i + 2] = b;
    }
}
