using System.Numerics;

namespace PoleSurroundV1.Core.Stitching;

/// <summary>
/// The simple world the stitcher assumes: flat ground at Z = 0, and everything else on a vertical
/// cylinder of radius <c>sceneDistance</c> around the pole. Each output ray is turned into a point on
/// that surface, and every camera is asked where it sees that point. Things that really sit on the
/// ground or near the scene distance line up across seams; things much closer do not (parallax).
/// </summary>
public static class SceneModel
{
    public static Vector3 Intersect(Vector3 eye, Vector3 dir, double sceneDistance)
    {
        double horiz = Math.Sqrt(dir.X * dir.X + dir.Y * dir.Y);
        double tWall = horiz > 1e-9 ? sceneDistance / horiz : double.PositiveInfinity;
        double tGround = dir.Z < -1e-9 ? eye.Z / -dir.Z : double.PositiveInfinity;
        double t = Math.Min(tWall, tGround);
        if (double.IsInfinity(t))
            t = sceneDistance; // straight up: any far point will do
        return eye + dir * (float)t;
    }

    /// <summary>Unit direction for a compass angle (degrees clockwise from rig front) and elevation.</summary>
    public static Vector3 Direction(double azimuthDeg, double elevationDeg)
    {
        double az = azimuthDeg * Math.PI / 180, el = elevationDeg * Math.PI / 180;
        return new Vector3(
            (float)(Math.Sin(az) * Math.Cos(el)),
            (float)(Math.Cos(az) * Math.Cos(el)),
            (float)Math.Sin(el));
    }

    /// <summary>Turns a horizontal vector clockwise (seen from above) by the given degrees.</summary>
    public static (double X, double Y) RotateClockwise(double x, double y, double degrees)
    {
        double a = degrees * Math.PI / 180, c = Math.Cos(a), s = Math.Sin(a);
        return (x * c + y * s, -x * s + y * c);
    }
}
