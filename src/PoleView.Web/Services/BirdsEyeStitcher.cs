using System.Diagnostics;
using PoleView.Web.Models;

namespace PoleView.Web.Services;

/// <summary>
/// Stitches up to 4 pole-mounted camera frames into a single top-down bird's-eye view frame
/// using a precomputed Inverse Perspective Mapping (IPM) lookup table and smooth overlap feathering.
/// </summary>
public sealed class BirdsEyeStitcher
{
    private readonly object _sync = new();
    private BirdsEyeConfig _config;
    private StitchLookupTable _lut;

    public BirdsEyeStitcher(BirdsEyeConfig initialConfig)
    {
        _config = initialConfig.Clone();
        _config.Normalize();
        var defaultDims = _config.Cameras.Select(_ => (_config.CaptureWidth, _config.CaptureHeight)).ToList();
        _lut = StitchLookupTable.Build(_config, defaultDims);
    }

    public double LastLutBuildMs
    {
        get
        {
            lock (_sync)
            {
                return _lut.BuildDurationMs;
            }
        }
    }

    public void UpdateConfiguration(BirdsEyeConfig newConfig)
    {
        var copy = newConfig.Clone();
        copy.Normalize();

        lock (_sync)
        {
            var dims = copy.Cameras.Select((cam, idx) =>
                idx < _lut.CameraLuts.Length && _lut.CameraLuts[idx].CameraId == cam.Id
                    ? (_lut.CameraLuts[idx].SourceWidth, _lut.CameraLuts[idx].SourceHeight)
                    : (copy.CaptureWidth, copy.CaptureHeight)).ToList();

            _config = copy;
            _lut = StitchLookupTable.Build(copy, dims);
        }
    }

    /// <summary>
    /// Stitches the latest available frames from the configured pole cameras into an RGB24 pixel buffer
    /// and encodes it to JPEG.
    /// </summary>
    public CameraFrame Stitch(IReadOnlyList<CameraFrame?> cameraFrames, out double stitchDurationMs)
    {
        var sw = Stopwatch.StartNew();

        BirdsEyeConfig config;
        StitchLookupTable lut;

        lock (_sync)
        {
            config = _config;
            var dims = new (int Width, int Height)[config.Cameras.Count];
            for (int i = 0; i < config.Cameras.Count; i++)
            {
                var frame = i < cameraFrames.Count ? cameraFrames[i] : null;
                dims[i] = frame is not null
                    ? (frame.Width, frame.Height)
                    : (i < _lut.CameraLuts.Length ? (_lut.CameraLuts[i].SourceWidth, _lut.CameraLuts[i].SourceHeight) : (config.CaptureWidth, config.CaptureHeight));
            }

            if (!_lut.MatchesDimensions(config, dims))
            {
                _lut = StitchLookupTable.Build(config, dims);
            }

            lut = _lut;
        }

        int outW = lut.OutputWidth;
        int outH = lut.OutputHeight;
        var outputPixels = new Rgb24[outW * outH];

        int camCount = lut.CameraLuts.Length;
        var activePixels = new Rgb24[]?[camCount];
        var activeWidths = new int[camCount];
        var activeGains = new float[camCount];
        var activeSamples = new LutSample[]?[camCount];

        for (int c = 0; c < camCount; c++)
        {
            var frame = c < cameraFrames.Count ? cameraFrames[c] : null;
            var camLut = lut.CameraLuts[c];
            if (frame is not null &&
                frame.Width == camLut.SourceWidth &&
                frame.Height == camLut.SourceHeight &&
                config.Cameras[c].Enabled)
            {
                activePixels[c] = frame.Pixels;
                activeWidths[c] = frame.Width;
                activeGains[c] = camLut.ExposureGain;
                activeSamples[c] = camLut.Samples;
            }
        }

        // Background color for uncovered areas / pole blind spot.
        var bgDark = new Rgb24(15, 20, 28);
        var bgGrid = new Rgb24(24, 32, 44);

        Parallel.For(0, outH, py =>
        {
            int rowBase = py * outW;
            bool gridY = (py % 24) == 0;

            for (int px = 0; px < outW; px++)
            {
                int idx = rowBase + px;
                float rSum = 0f;
                float gSum = 0f;
                float bSum = 0f;
                float wSum = 0f;

                for (int c = 0; c < camCount; c++)
                {
                    var samples = activeSamples[c];
                    if (samples is null)
                    {
                        continue;
                    }

                    var sample = samples[idx];
                    if (!sample.IsValid)
                    {
                        continue;
                    }

                    var src = activePixels[c]!;
                    int srcW = activeWidths[c];
                    int o00 = sample.Offset00;

                    var p00 = src[o00];
                    var p10 = src[o00 + 1];
                    var p01 = src[o00 + srcW];
                    var p11 = src[o00 + srcW + 1];

                    float r = (p00.R * sample.W00 + p10.R * sample.W10 + p01.R * sample.W01 + p11.R * sample.W11) * (1f / 256f);
                    float g = (p00.G * sample.W00 + p10.G * sample.W10 + p01.G * sample.W01 + p11.G * sample.W11) * (1f / 256f);
                    float b = (p00.B * sample.W00 + p10.B * sample.W10 + p01.B * sample.W01 + p11.B * sample.W11) * (1f / 256f);

                    float gain = activeGains[c];
                    float w = sample.BlendWeight;

                    rSum += r * gain * w;
                    gSum += g * gain * w;
                    bSum += b * gain * w;
                    wSum += w;
                }

                if (wSum > 0f)
                {
                    float invW = 1f / wSum;
                    outputPixels[idx] = new Rgb24(
                        (byte)Math.Clamp(rSum * invW, 0f, 255f),
                        (byte)Math.Clamp(gSum * invW, 0f, 255f),
                        (byte)Math.Clamp(bSum * invW, 0f, 255f));
                }
                else
                {
                    outputPixels[idx] = (gridY || (px % 24) == 0) ? bgGrid : bgDark;
                }
            }
        });

        DrawOverlays(outputPixels, outW, outH, config, lut);

        byte[] jpeg = CameraFrame.EncodeJpeg(outputPixels, outW, outH, config.JpegQuality);
        sw.Stop();
        stitchDurationMs = sw.Elapsed.TotalMilliseconds;

        return new CameraFrame(outW, outH, outputPixels, jpeg, DateTimeOffset.UtcNow);
    }

    private static void DrawOverlays(Rgb24[] pixels, int width, int height, BirdsEyeConfig config, StitchLookupTable lut)
    {
        double cx = width * 0.5;
        double cy = height * 0.5;
        double pixelsPerMeter = 1.0 / lut.MetersPerPixel;

        // 1. Optional seam guides showing boundaries between adjacent camera sectors.
        if (config.ShowSeamGuides && config.Cameras.Count > 1)
        {
            var seamColor = new Rgb24(250, 204, 21);
            double maxR = Math.Sqrt(cx * cx + cy * cy);
            double halfSector = 180.0 / config.Cameras.Count;

            foreach (var cam in config.Cameras)
            {
                double seamAngleRad = (cam.AzimuthDegrees + halfSector) * Math.PI / 180.0;
                int x1 = (int)Math.Round(cx + Math.Sin(seamAngleRad) * maxR);
                int y1 = (int)Math.Round(cy - Math.Cos(seamAngleRad) * maxR);
                PixelDrawing.DrawLine(pixels, width, height, (int)cx, (int)cy, x1, y1, seamColor, 0.55f, dashed: true);
            }
        }

        // 2. Optional concentric range rings centered on the pole.
        if (config.ShowRangeRings && config.RangeRingSpacingMeters > 0)
        {
            var ringColor = new Rgb24(148, 210, 255);
            var labelFg = new Rgb24(210, 236, 255);
            var labelBg = new Rgb24(12, 18, 28);

            for (double rMeters = config.RangeRingSpacingMeters; rMeters <= config.CoverageRadiusMeters + 0.01; rMeters += config.RangeRingSpacingMeters)
            {
                double rPx = rMeters * pixelsPerMeter;
                PixelDrawing.DrawCircle(pixels, width, height, cx, cy, rPx, ringColor, 0.42f, dashed: true);

                string label = rMeters % 1.0 == 0 ? $"{rMeters:0}M" : $"{rMeters:0.0}M";
                int lx = (int)Math.Round(cx + rPx * 0.7071) + 4;
                int ly = (int)Math.Round(cy - rPx * 0.7071) - 4;
                if (lx > 8 && lx < width - 40 && ly > 10 && ly < height - 16)
                {
                    PixelDrawing.DrawTextWithBadge(pixels, width, height, lx, ly, label, labelFg, labelBg, 0.65f, scale: 1, padding: 2);
                }
            }
        }

        // 3. Pole center marker (blind-spot collar + T-post crosshair).
        double polePx = Math.Max(10.0, config.PoleBlindSpotRadiusMeters * pixelsPerMeter);
        PixelDrawing.FillCircle(pixels, width, height, cx, cy, polePx, new Rgb24(18, 24, 34), 0.90f);
        PixelDrawing.DrawCircle(pixels, width, height, cx, cy, polePx, new Rgb24(56, 189, 248), 0.85f);
        PixelDrawing.DrawLine(pixels, width, height, (int)cx - 6, (int)cy, (int)cx + 6, (int)cy, new Rgb24(56, 189, 248), 0.9f);
        PixelDrawing.DrawLine(pixels, width, height, (int)cx, (int)cy - 6, (int)cx, (int)cy + 6, new Rgb24(56, 189, 248), 0.9f);
        PixelDrawing.FillCircle(pixels, width, height, cx, cy, 3.0, new Rgb24(248, 250, 252), 1.0f);

        // 4. Optional compass rose badges at top/right/bottom/left.
        if (config.ShowCompassOverlay)
        {
            var badgeBg = new Rgb24(12, 18, 28);
            var northFg = new Rgb24(248, 113, 113);
            var cardinalFg = new Rgb24(226, 232, 240);

            int pad = 12;
            PixelDrawing.DrawTextWithBadge(pixels, width, height, (width - PixelDrawing.MeasureTextWidth("N", 2)) / 2, pad, "N", northFg, badgeBg, 0.78f, scale: 2, padding: 5);
            PixelDrawing.DrawTextWithBadge(pixels, width, height, (width - PixelDrawing.MeasureTextWidth("S", 2)) / 2, height - pad - 14, "S", cardinalFg, badgeBg, 0.78f, scale: 2, padding: 5);
            PixelDrawing.DrawTextWithBadge(pixels, width, height, pad, (height - 14) / 2, "W", cardinalFg, badgeBg, 0.78f, scale: 2, padding: 5);
            PixelDrawing.DrawTextWithBadge(pixels, width, height, width - pad - PixelDrawing.MeasureTextWidth("E", 2), (height - 14) / 2, "E", cardinalFg, badgeBg, 0.78f, scale: 2, padding: 5);
        }
    }
}
