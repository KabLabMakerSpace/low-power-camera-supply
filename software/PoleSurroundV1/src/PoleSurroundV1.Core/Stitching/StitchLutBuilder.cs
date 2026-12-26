using System.Numerics;
using PoleSurroundV1.Core.Configuration;
using PoleSurroundV1.Core.Geometry;

namespace PoleSurroundV1.Core.Stitching;

/// <summary>Builds <see cref="StitchLut"/> tables for the 360 surround strip and the top-down view.</summary>
public static class StitchLutBuilder
{
    /// <summary>Compass angle (rig yaw, degrees) at the centre of the panorama.</summary>
    public static double PanoramaCenterYaw(PanoramaOptions options, double rigHeadingDeg) =>
        options.NorthUp ? -rigHeadingDeg : 0.0;

    /// <summary>Rig-space ground point under a top-down output pixel.</summary>
    public static (double X, double Y) TopDownGroundPoint(TopDownOptions options, double rigHeadingDeg, double px, double py)
    {
        double metresPerPx = 2 * options.RangeM / options.SizePx;
        double sx = (px - options.SizePx / 2.0) * metresPerPx;
        double sy = (options.SizePx / 2.0 - py) * metresPerPx;
        return options.NorthUp ? SceneModel.RotateClockwise(sx, sy, -rigHeadingDeg) : (sx, sy);
    }

    private static int SourceWidth(IReadOnlyList<CameraModel> cameras) => cameras.Count == 0 ? 0 : cameras[0].Width;

    private static int SourceHeight(IReadOnlyList<CameraModel> cameras) => cameras.Count == 0 ? 0 : cameras[0].Height;

    public static Vector3 EyeFor(IReadOnlyList<CameraModel> cameras) =>
        new(0, 0, cameras.Count == 0 ? 1.5f : cameras.Average(c => c.Position.Z));

    public static StitchLut BuildPanorama(
        IReadOnlyList<CameraModel> cameras, PanoramaOptions options, double rigHeadingDeg, double featherFraction)
    {
        var lut = new StitchLut(options.Width, options.Height, cameras.Count, SourceWidth(cameras), SourceHeight(cameras));
        var eye = EyeFor(cameras);
        double centerYaw = PanoramaCenterYaw(options, rigHeadingDeg);
        double span = options.MaxElevationDeg - options.MinElevationDeg;

        Parallel.For(0, options.Height, j =>
        {
            double elev = options.MaxElevationDeg - (j + 0.5) / options.Height * span;
            for (int i = 0; i < options.Width; i++)
            {
                double az = centerYaw - 180 + (i + 0.5) / options.Width * 360;
                var dir = SceneModel.Direction(az, elev);
                var point = SceneModel.Intersect(eye, dir, options.SceneDistanceM);
                Fill(lut, j * options.Width + i, cameras, point, featherFraction);
            }
        });
        return lut;
    }

    public static StitchLut BuildTopDown(
        IReadOnlyList<CameraModel> cameras, TopDownOptions options, double rigHeadingDeg, double featherFraction)
    {
        int size = options.SizePx;
        var lut = new StitchLut(size, size, cameras.Count, SourceWidth(cameras), SourceHeight(cameras));
        Parallel.For(0, size, j =>
        {
            for (int i = 0; i < size; i++)
            {
                int index = j * size + i;
                var (x, y) = TopDownGroundPoint(options, rigHeadingDeg, i + 0.5, j + 0.5);
                if (x * x + y * y <= options.PoleMarkerRadiusM * options.PoleMarkerRadiusM)
                {
                    lut.Cam0[index] = StitchLut.Pole;
                    continue;
                }
                Fill(lut, index, cameras, new Vector3((float)x, (float)y, 0), featherFraction);
            }
        });
        return lut;
    }

    /// <summary>How much a camera should count for a pixel it sees at (u, v): fades to 0 at the image edges.</summary>
    public static double SampleWeight(CameraModel cam, Vector3 point, double u, double v, double featherFraction)
    {
        double ex = Math.Min(u, cam.Width - u) / (featherFraction * cam.Width);
        double ey = Math.Min(v, cam.Height - v) / (featherFraction * cam.Height);
        double t = Math.Clamp(Math.Min(ex, ey), 0, 1);
        double edge = t * t * (3 - 2 * t);
        var dir = Vector3.Normalize(point - cam.Position);
        double centred = Math.Max(0.05, Vector3.Dot(dir, cam.Forward));
        return edge * centred;
    }

    private static void Fill(StitchLut lut, int index, IReadOnlyList<CameraModel> cameras, Vector3 point, double feather)
    {
        int best = -1, second = -1;
        double bw = 0, sw = 0, bu = 0, bv = 0, su = 0, sv = 0;
        for (int c = 0; c < cameras.Count; c++)
        {
            var cam = cameras[c];
            if (!cam.TryProject(point, out var u, out var v))
                continue;
            double w = SampleWeight(cam, point, u, v, feather);
            if (w <= 0)
                continue;
            if (w > bw)
            {
                second = best; sw = bw; su = bu; sv = bv;
                best = c; bw = w; bu = u; bv = v;
            }
            else if (w > sw)
            {
                second = c; sw = w; su = u; sv = v;
            }
        }

        if (best < 0)
            return;
        lut.Cam0[index] = (sbyte)best;
        lut.U0[index] = (float)bu;
        lut.V0[index] = (float)bv;
        if (second < 0)
        {
            lut.W0[index] = 1f;
            return;
        }
        lut.W0[index] = (float)(bw / (bw + sw));
        lut.Cam1[index] = (sbyte)second;
        lut.U1[index] = (float)su;
        lut.V1[index] = (float)sv;
    }
}
