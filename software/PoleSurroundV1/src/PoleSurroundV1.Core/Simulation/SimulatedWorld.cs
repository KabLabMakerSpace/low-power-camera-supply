using System.Numerics;
using PoleSurroundV1.Core.Configuration;

namespace PoleSurroundV1.Core.Simulation;

/// <summary>
/// A synthetic yard around the pole, used instead of real cameras: gridded grass with distance rings,
/// a fence ring painted in eight coloured sectors with a tick every 10°, sky, and a red ball that
/// circles the pole. Every line is placed so that bad stitching shows up as a visible break.
/// </summary>
public sealed class SimulatedWorld
{
    private static readonly (byte R, byte G, byte B)[] SectorColors =
    [
        (200, 60, 60),   // 0-45   front-right
        (220, 140, 40),
        (210, 200, 60),
        (80, 170, 80),
        (60, 160, 190),  // 180-225 back-left
        (70, 90, 200),
        (140, 80, 190),
        (200, 90, 160),
    ];

    private readonly SimulationOptions _options;

    public SimulatedWorld(SimulationOptions options) => _options = options;

    public const float MarkerRadiusM = 0.35f;
    public const float MarkerHeightM = 0.6f;

    public bool ShowMarker => _options.ShowMovingMarker;

    public Vector3 MarkerCenter(double timeS)
    {
        double a = 2 * Math.PI * timeS / Math.Max(1, _options.MarkerPeriodS);
        return new Vector3(
            (float)(_options.MarkerOrbitM * Math.Sin(a)),
            (float)(_options.MarkerOrbitM * Math.Cos(a)),
            MarkerHeightM);
    }

    /// <summary>Colour seen along a ray, without the moving marker.</summary>
    public (byte R, byte G, byte B) ShadeStatic(Vector3 origin, Vector3 dir)
    {
        double tGround = dir.Z < -1e-9 ? origin.Z / -dir.Z : double.PositiveInfinity;
        double tWall = WallHit(origin, dir);

        if (tWall < tGround)
        {
            var p = origin + dir * (float)tWall;
            if (p.Z >= 0 && p.Z <= _options.WallHeightM)
                return WallColor(p);
        }

        if (!double.IsInfinity(tGround))
            return GroundColor(origin + dir * (float)tGround);

        return SkyColor(dir);
    }

    /// <summary>Distance along the ray to the moving marker, or infinity.</summary>
    public double MarkerHit(Vector3 origin, Vector3 dir, double timeS, out Vector3 normal)
    {
        normal = default;
        var c = MarkerCenter(timeS);
        var oc = origin - c;
        double b = Vector3.Dot(oc, dir);
        double cc = Vector3.Dot(oc, oc) - MarkerRadiusM * MarkerRadiusM;
        double disc = b * b - cc;
        if (disc < 0)
            return double.PositiveInfinity;
        double t = -b - Math.Sqrt(disc);
        if (t <= 0)
            return double.PositiveInfinity;
        normal = Vector3.Normalize(origin + dir * (float)t - c);
        return t;
    }

    public static (byte R, byte G, byte B) MarkerColor(Vector3 normal)
    {
        var light = Vector3.Normalize(new Vector3(0.3f, -0.4f, 0.85f));
        double shade = 0.35 + 0.65 * Math.Max(0, Vector3.Dot(normal, light));
        return ((byte)(235 * shade), (byte)(40 * shade), (byte)(40 * shade));
    }

    /// <summary>Full colour along a ray at a moment in time, marker included.</summary>
    public (byte R, byte G, byte B) Shade(Vector3 origin, Vector3 dir, double timeS)
    {
        if (ShowMarker)
        {
            double tm = MarkerHit(origin, dir, timeS, out var n);
            if (!double.IsInfinity(tm) && tm < VisibleDistance(origin, dir))
                return MarkerColor(n);
        }
        return ShadeStatic(origin, dir);
    }

    private double VisibleDistance(Vector3 origin, Vector3 dir)
    {
        double tGround = dir.Z < -1e-9 ? origin.Z / -dir.Z : double.PositiveInfinity;
        return Math.Min(tGround, WallHit(origin, dir));
    }

    private double WallHit(Vector3 o, Vector3 d)
    {
        double a = d.X * d.X + d.Y * d.Y;
        if (a < 1e-12)
            return double.PositiveInfinity;
        double b = 2 * (o.X * d.X + o.Y * d.Y);
        double c = o.X * o.X + o.Y * o.Y - _options.WallDistanceM * _options.WallDistanceM;
        double disc = b * b - 4 * a * c;
        if (disc < 0)
            return double.PositiveInfinity;
        double t = (-b + Math.Sqrt(disc)) / (2 * a);
        return t > 0 ? t : double.PositiveInfinity;
    }

    private (byte R, byte G, byte B) WallColor(Vector3 p)
    {
        double az = Azimuth(p.X, p.Y);
        if (Near(az, 45, 0.9))
            return (15, 15, 15);
        if (Near(az, 10, 0.35))
            return (245, 245, 245);
        if (p.Z is > 1.0f and < 1.12f)
            return (40, 40, 40);
        var (r, g, b) = SectorColors[(int)(az / 45) % 8];
        // Gentle vertical gradient so up/down misalignment is visible too.
        double k = 0.75 + 0.25 * (p.Z / _options.WallHeightM);
        return ((byte)(r * k), (byte)(g * k), (byte)(b * k));
    }

    private static (byte R, byte G, byte B) GroundColor(Vector3 p)
    {
        double dist = Math.Sqrt(p.X * p.X + p.Y * p.Y);
        double az = Azimuth(p.X, p.Y);

        // Front line (yaw 0) in red so the stud-face direction is obvious.
        if (Math.Abs(p.X) < 0.04 && p.Y > 0)
            return (220, 30, 30);
        // Rings every metre.
        double ring = Math.Abs(dist - Math.Round(dist));
        if (dist > 0.5 && ring < 0.03)
            return (235, 235, 220);
        // Spokes every 45 degrees (perpendicular distance to the spoke line).
        double spokeAz = Math.Round(az / 45) * 45 * Math.PI / 180;
        double perp = Math.Abs(p.X * Math.Cos(spokeAz) - p.Y * Math.Sin(spokeAz));
        if (perp < 0.025 && dist > 0.3)
            return (230, 210, 90);
        // Half-metre checker of two greens.
        bool even = (((int)Math.Floor(p.X * 2) + (int)Math.Floor(p.Y * 2)) & 1) == 0;
        return even ? ((byte)70, (byte)125, (byte)60) : ((byte)95, (byte)150, (byte)75);
    }

    private static (byte R, byte G, byte B) SkyColor(Vector3 dir)
    {
        double t = Math.Clamp(dir.Z, 0, 1);
        return ((byte)(150 - 90 * t), (byte)(190 - 80 * t), (byte)(235 - 20 * t));
    }

    /// <summary>Degrees clockwise from rig front, 0..360.</summary>
    public static double Azimuth(double x, double y)
    {
        double a = Math.Atan2(x, y) * 180 / Math.PI;
        return a < 0 ? a + 360 : a;
    }

    private static bool Near(double angle, double step, double halfWidth)
    {
        double m = angle % step;
        return m < halfWidth || step - m < halfWidth;
    }
}
