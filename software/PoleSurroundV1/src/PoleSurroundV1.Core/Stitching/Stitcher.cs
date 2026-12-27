using PoleSurroundV1.Core.Imaging;

namespace PoleSurroundV1.Core.Stitching;

/// <summary>Applies a <see cref="StitchLut"/> to the latest camera frames.</summary>
public static class Stitcher
{
    /// <summary>Main colour of areas no camera sees. They are drawn with diagonal stripes of this and <see cref="NoCoverageStripe"/>.</summary>
    public static readonly (byte R, byte G, byte B) NoCoverageColor = (18, 20, 28);

    public static readonly (byte R, byte G, byte B) NoCoverageStripe = (44, 47, 58);
    public static readonly (byte R, byte G, byte B) PoleColor = (110, 110, 118);

    /// <summary>
    /// Fills <paramref name="output"/> from <paramref name="frames"/> (indexed like the cameras the table was built from).
    /// A null frame, or one of the wrong size, counts as a camera with no picture; its share goes to the other camera.
    /// </summary>
    public static void Render(StitchLut lut, IReadOnlyList<RgbFrame?> frames, RgbFrame output)
    {
        if (output.Width != lut.Width || output.Height != lut.Height)
            throw new ArgumentException("Output frame size must match the lookup table.", nameof(output));

        var usable = new RgbFrame?[lut.CameraCount];
        for (int c = 0; c < lut.CameraCount && c < frames.Count; c++)
        {
            var f = frames[c];
            if (f is not null && f.Width == lut.SourceWidth && f.Height == lut.SourceHeight)
                usable[c] = f;
        }

        var dst = output.Data;
        Parallel.For(0, lut.Height, j =>
        {
            int rowStart = j * lut.Width;
            for (int i = 0; i < lut.Width; i++)
            {
                int k = rowStart + i;
                int o = k * 3;
                sbyte c0 = lut.Cam0[k];
                if (c0 == StitchLut.Pole)
                {
                    (dst[o], dst[o + 1], dst[o + 2]) = PoleColor;
                    continue;
                }

                var f0 = c0 >= 0 ? usable[c0] : null;
                sbyte c1 = lut.Cam1[k];
                var f1 = c1 >= 0 ? usable[c1] : null;
                float w0 = f0 is null ? 0f : (f1 is null ? 1f : lut.W0[k]);
                float w1 = f1 is null ? 0f : 1f - w0;

                if (w0 <= 0 && w1 <= 0)
                {
                    (dst[o], dst[o + 1], dst[o + 2]) = IsUnseen(i, j) ? NoCoverageStripe : NoCoverageColor;
                    continue;
                }

                float r = 0, g = 0, b = 0;
                if (w0 > 0)
                    Accumulate(f0!, lut.U0[k], lut.V0[k], w0, ref r, ref g, ref b);
                if (w1 > 0)
                    Accumulate(f1!, lut.U1[k], lut.V1[k], w1, ref r, ref g, ref b);
                dst[o] = ToByte(r);
                dst[o + 1] = ToByte(g);
                dst[o + 2] = ToByte(b);
            }
        });
    }

    /// <summary>True on the stripes of the hatch pattern used for unseen areas.</summary>
    public static bool IsUnseen(int x, int y) => ((x + y) / 6) % 3 == 0;

    private static byte ToByte(float value) => (byte)Math.Clamp((int)(value + 0.5f), 0, 255);

    /// <summary>Bilinear sample at continuous pixel coordinates (pixel centres at +0.5).</summary>
    private static void Accumulate(RgbFrame frame, float u, float v, float weight, ref float r, ref float g, ref float b)
    {
        float x = Math.Clamp(u - 0.5f, 0, frame.Width - 1);
        float y = Math.Clamp(v - 0.5f, 0, frame.Height - 1);
        int x0 = (int)x, y0 = (int)y;
        int x1 = Math.Min(x0 + 1, frame.Width - 1), y1 = Math.Min(y0 + 1, frame.Height - 1);
        float fx = x - x0, fy = y - y0;
        float w00 = (1 - fx) * (1 - fy) * weight, w10 = fx * (1 - fy) * weight;
        float w01 = (1 - fx) * fy * weight, w11 = fx * fy * weight;
        var d = frame.Data;
        int stride = frame.Width * 3;
        int a = y0 * stride + x0 * 3, bb = y0 * stride + x1 * 3, c = y1 * stride + x0 * 3, e = y1 * stride + x1 * 3;
        r += d[a] * w00 + d[bb] * w10 + d[c] * w01 + d[e] * w11;
        g += d[a + 1] * w00 + d[bb + 1] * w10 + d[c + 1] * w01 + d[e + 1] * w11;
        b += d[a + 2] * w00 + d[bb + 2] * w10 + d[c + 2] * w01 + d[e + 2] * w11;
    }
}
