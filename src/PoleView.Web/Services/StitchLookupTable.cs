using System.Diagnostics;
using PoleView.Web.Models;

namespace PoleView.Web.Services;

/// <summary>
/// Precomputed bilinear sampling and feather-blending entry for one output pixel from one camera.
/// </summary>
public readonly struct LutSample
{
    public readonly int Offset00;
    public readonly ushort W00;
    public readonly ushort W10;
    public readonly ushort W01;
    public readonly ushort W11;
    public readonly float BlendWeight;

    public bool IsValid => Offset00 >= 0 && BlendWeight > 0f;

    public LutSample(int offset00, ushort w00, ushort w10, ushort w01, ushort w11, float blendWeight)
    {
        Offset00 = offset00;
        W00 = w00;
        W10 = w10;
        W01 = w01;
        W11 = w11;
        BlendWeight = blendWeight;
    }

    public static readonly LutSample Invalid = new(-1, 0, 0, 0, 0, 0f);
}

public sealed class CameraLut
{
    public string CameraId { get; }
    public int SourceWidth { get; }
    public int SourceHeight { get; }
    public float ExposureGain { get; }
    public LutSample[] Samples { get; }

    public CameraLut(string cameraId, int sourceWidth, int sourceHeight, float exposureGain, LutSample[] samples)
    {
        CameraId = cameraId;
        SourceWidth = sourceWidth;
        SourceHeight = sourceHeight;
        ExposureGain = exposureGain;
        Samples = samples;
    }
}

/// <summary>
/// Precomputed per-pixel Inverse Perspective Mapping (IPM) lookup table for all pole cameras.
/// Built once on startup and rebuilt only when calibration or an incoming camera's resolution changes.
/// </summary>
public sealed class StitchLookupTable
{
    public int OutputWidth { get; }
    public int OutputHeight { get; }
    public double CoverageRadiusMeters { get; }
    public double MetersPerPixel { get; }
    public double BuildDurationMs { get; }
    public CameraLut[] CameraLuts { get; }

    private StitchLookupTable(
        int outputWidth,
        int outputHeight,
        double coverageRadiusMeters,
        double metersPerPixel,
        double buildDurationMs,
        CameraLut[] cameraLuts)
    {
        OutputWidth = outputWidth;
        OutputHeight = outputHeight;
        CoverageRadiusMeters = coverageRadiusMeters;
        MetersPerPixel = metersPerPixel;
        BuildDurationMs = buildDurationMs;
        CameraLuts = cameraLuts;
    }

    public static StitchLookupTable Build(BirdsEyeConfig config, IReadOnlyList<(int Width, int Height)> sourceDimensions)
    {
        var sw = Stopwatch.StartNew();

        int outW = config.OutputWidth;
        int outH = config.OutputHeight;
        double radius = config.CoverageRadiusMeters;
        double metersPerPixel = (2.0 * radius) / Math.Min(outW, outH);
        double poleBlindSpotSq = config.PoleBlindSpotRadiusMeters * config.PoleBlindSpotRadiusMeters;

        int camCount = config.Cameras.Count;
        var luts = new CameraLut[camCount];

        // Compute angular sector half-width for evenly spaced cameras (45° for 4-way quad mount).
        double defaultHalfSector = camCount > 0 ? 180.0 / camCount : 45.0;
        double halfFeather = Math.Max(1.0, config.BlendFeatherDegrees * 0.5);

        for (int c = 0; c < camCount; c++)
        {
            var cam = config.Cameras[c];
            (int srcW, int srcH) = c < sourceDimensions.Count && sourceDimensions[c].Width > 1 && sourceDimensions[c].Height > 1
                ? sourceDimensions[c]
                : (config.CaptureWidth, config.CaptureHeight);

            var samples = new LutSample[outW * outH];
            if (!cam.Enabled)
            {
                Array.Fill(samples, LutSample.Invalid);
                luts[c] = new CameraLut(cam.Id, srcW, srcH, (float)cam.ExposureGain, samples);
                continue;
            }

            var pose = new CameraPose(cam);
            HomographyMatrix? manualH = null;
            if (cam.ManualHomography is { Enabled: true } mh)
            {
                manualH = HomographyMatrix.TryCompute(mh.GroundMeters, mh.SourceNormalized);
            }

            double edgeMargin = config.EdgeMarginFraction;
            double camAzimuth = cam.AzimuthDegrees;

            Parallel.For(0, outH, py =>
            {
                double groundY = (outH * 0.5 - (py + 0.5)) * metersPerPixel;
                int rowBase = py * outW;

                for (int px = 0; px < outW; px++)
                {
                    double groundX = (px + 0.5 - outW * 0.5) * metersPerPixel;
                    double distSq = groundX * groundX + groundY * groundY;

                    if (distSq < poleBlindSpotSq)
                    {
                        samples[rowBase + px] = LutSample.Invalid;
                        continue;
                    }

                    double u, v;
                    bool projected;
                    if (manualH is not null)
                    {
                        projected = manualH.TryTransform(groundX, groundY, out double nu, out double nv);
                        u = nu * srcW;
                        v = nv * srcH;
                    }
                    else
                    {
                        projected = pose.TryProjectGroundPoint(groundX, groundY, srcW, srcH, out u, out v);
                    }

                    if (!projected || u < 0.0 || v < 0.0 || u >= srcW - 1.0 || v >= srcH - 1.0)
                    {
                        samples[rowBase + px] = LutSample.Invalid;
                        continue;
                    }

                    // Angular feathering around the camera's sector so adjacent camera overlaps blend smoothly.
                    double pixelAzimuth = AngleMath.GroundAzimuthDegrees(groundX, groundY);
                    double deltaAngle = Math.Abs(AngleMath.WrapDegrees180(pixelAzimuth - camAzimuth));

                    double angularWeight;
                    if (deltaAngle <= defaultHalfSector - halfFeather)
                    {
                        angularWeight = 1.0;
                    }
                    else if (deltaAngle >= defaultHalfSector + halfFeather)
                    {
                        // Tiny fallback weight keeps the sample available if an adjacent camera drops offline,
                        // while contributing negligibly when both cameras are live.
                        angularWeight = 0.0005;
                    }
                    else
                    {
                        double t = (deltaAngle - (defaultHalfSector - halfFeather)) / (2.0 * halfFeather);
                        // Raised-cosine smoothstep from 1 down to 0.0005
                        angularWeight = 0.0005 + 0.9995 * (0.5 * (1.0 + Math.Cos(Math.PI * t)));
                    }

                    // Smooth fade near source frame edges to prevent harsh border seams.
                    double edgeWeight = 1.0;
                    if (edgeMargin > 1e-4)
                    {
                        double nx = u / srcW;
                        double ny = v / srcH;
                        double minEdge = Math.Min(Math.Min(nx, 1.0 - nx), Math.Min(ny, 1.0 - ny));
                        if (minEdge < edgeMargin)
                        {
                            double et = Math.Clamp(minEdge / edgeMargin, 0.0, 1.0);
                            edgeWeight = et * et * (3.0 - 2.0 * et);
                        }
                    }

                    float blendWeight = (float)(angularWeight * edgeWeight);
                    if (blendWeight <= 1e-6f)
                    {
                        samples[rowBase + px] = LutSample.Invalid;
                        continue;
                    }

                    int x0 = (int)u;
                    int y0 = (int)v;
                    double fx = u - x0;
                    double fy = v - y0;

                    ushort w00 = (ushort)Math.Round((1.0 - fx) * (1.0 - fy) * 256.0);
                    ushort w10 = (ushort)Math.Round(fx * (1.0 - fy) * 256.0);
                    ushort w01 = (ushort)Math.Round((1.0 - fx) * fy * 256.0);
                    ushort w11 = (ushort)Math.Max(0, 256 - w00 - w10 - w01);

                    samples[rowBase + px] = new LutSample(
                        y0 * srcW + x0,
                        w00, w10, w01, w11,
                        blendWeight);
                }
            });

            luts[c] = new CameraLut(cam.Id, srcW, srcH, (float)cam.ExposureGain, samples);
        }

        sw.Stop();
        return new StitchLookupTable(outW, outH, radius, metersPerPixel, sw.Elapsed.TotalMilliseconds, luts);
    }

    public bool MatchesDimensions(BirdsEyeConfig config, IReadOnlyList<(int Width, int Height)> sourceDimensions)
    {
        if (OutputWidth != config.OutputWidth ||
            OutputHeight != config.OutputHeight ||
            CameraLuts.Length != config.Cameras.Count)
        {
            return false;
        }

        for (int i = 0; i < CameraLuts.Length; i++)
        {
            if (i < sourceDimensions.Count && sourceDimensions[i].Width > 1 && sourceDimensions[i].Height > 1)
            {
                if (CameraLuts[i].SourceWidth != sourceDimensions[i].Width ||
                    CameraLuts[i].SourceHeight != sourceDimensions[i].Height)
                {
                    return false;
                }
            }
        }

        return true;
    }
}
