using System.Runtime.InteropServices;
using StbImageSharp;
using StbImageWriteSharp;

namespace PoleView.Web.Services;

/// <summary>
/// Compact 24-bit RGB pixel struct laid out sequentially in memory as [R, G, B].
/// </summary>
[StructLayout(LayoutKind.Sequential, Pack = 1)]
public readonly record struct Rgb24(byte R, byte G, byte B);

/// <summary>
/// Immutable decoded RGB24 frame paired with its encoded JPEG bytes for zero-copy streaming and stitching.
/// </summary>
public sealed class CameraFrame
{
    public int Width { get; }
    public int Height { get; }
    public Rgb24[] Pixels { get; }
    public byte[] JpegBytes { get; }
    public DateTimeOffset CapturedUtc { get; }

    public CameraFrame(int width, int height, Rgb24[] pixels, byte[] jpegBytes, DateTimeOffset capturedUtc)
    {
        Width = width;
        Height = height;
        Pixels = pixels;
        JpegBytes = jpegBytes;
        CapturedUtc = capturedUtc;
    }

    public static CameraFrame FromJpegBytes(byte[] jpegBytes, DateTimeOffset? capturedUtc = null)
    {
        var decoded = ImageResult.FromMemory(jpegBytes, StbImageSharp.ColorComponents.RedGreenBlue);
        var pixels = MemoryMarshal.Cast<byte, Rgb24>(decoded.Data.AsSpan()).ToArray();
        return new CameraFrame(decoded.Width, decoded.Height, pixels, jpegBytes, capturedUtc ?? DateTimeOffset.UtcNow);
    }

    public static byte[] EncodeJpeg(Rgb24[] pixels, int width, int height, int quality)
    {
        byte[] rawRgb = MemoryMarshal.AsBytes(pixels.AsSpan()).ToArray();
        using var ms = new MemoryStream(Math.Max(16 * 1024, width * height / 4));
        var writer = new ImageWriter();
        writer.WriteJpg(rawRgb, width, height, StbImageWriteSharp.ColorComponents.RedGreenBlue, ms, quality);
        return ms.ToArray();
    }
}
