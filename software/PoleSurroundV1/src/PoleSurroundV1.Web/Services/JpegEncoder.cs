using Microsoft.Extensions.Options;
using PoleSurroundV1.Core.Configuration;
using PoleSurroundV1.Core.Imaging;
using SkiaSharp;

namespace PoleSurroundV1.Web.Services;

/// <summary>Encodes RGB frames to JPEG with SkiaSharp.</summary>
public sealed class JpegEncoder
{
    private readonly int _quality;

    public JpegEncoder(IOptions<PoleRigOptions> options) => _quality = options.Value.JpegQuality;

    public JpegEncoder(int quality) => _quality = quality;

    public byte[] Encode(RgbFrame frame)
    {
        var info = new SKImageInfo(frame.Width, frame.Height, SKColorType.Rgba8888, SKAlphaType.Opaque);
        var rgba = new byte[frame.Width * frame.Height * 4];
        var src = frame.Data;
        for (int p = 0, s = 0, d = 0; p < frame.Width * frame.Height; p++, s += 3, d += 4)
        {
            rgba[d] = src[s];
            rgba[d + 1] = src[s + 1];
            rgba[d + 2] = src[s + 2];
            rgba[d + 3] = 255;
        }

        using var image = SKImage.FromPixelCopy(info, rgba);
        using var data = image.Encode(SKEncodedImageFormat.Jpeg, _quality);
        return data.ToArray();
    }
}
