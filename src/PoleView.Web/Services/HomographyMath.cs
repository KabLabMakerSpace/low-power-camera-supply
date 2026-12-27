using System.Numerics;
using PoleView.Web.Models;

namespace PoleView.Web.Services;

/// <summary>
/// 3D pinhole camera projection model for pole-mounted cameras looking down onto the ground plane (Z = 0),
/// plus 4-point Direct Linear Transform (DLT) homography estimation for manual ground-plane calibration.
/// Coordinate convention:
///   World ground plane is Z = 0, pole centerline is (0, 0, Z).
///   +X = East (right in bird's-eye view), +Y = North (up in bird's-eye view), +Z = Up.
/// </summary>
public readonly struct CameraPose
{
    public Vector3 Position { get; }
    public Vector3 Right { get; }    // +x_c in camera image
    public Vector3 Down { get; }     // +y_c in camera image
    public Vector3 Forward { get; }  // +z_c optical axis
    public double AzimuthDegrees { get; }
    public double HorizontalFovRadians { get; }
    public double RadialDistortionK1 { get; }

    public CameraPose(CameraConfig config)
    {
        AzimuthDegrees = config.AzimuthDegrees;
        HorizontalFovRadians = config.HorizontalFovDegrees * Math.PI / 180.0;
        RadialDistortionK1 = config.RadialDistortionK1;

        double yaw = config.AzimuthDegrees * Math.PI / 180.0;
        double pitch = config.TiltDownDegrees * Math.PI / 180.0;
        double roll = config.RollDegrees * Math.PI / 180.0;

        float sinYaw = (float)Math.Sin(yaw);
        float cosYaw = (float)Math.Cos(yaw);
        float sinPitch = (float)Math.Sin(pitch);
        float cosPitch = (float)Math.Cos(pitch);
        float sinRoll = (float)Math.Sin(roll);
        float cosRoll = (float)Math.Cos(roll);

        Position = new Vector3(
            (float)(config.RadialOffsetMeters * sinYaw),
            (float)(config.RadialOffsetMeters * cosYaw),
            (float)config.MountHeightMeters);

        var flatForward = new Vector3(sinYaw, cosYaw, 0f);
        var flatRight = new Vector3(cosYaw, -sinYaw, 0f);
        var worldUp = new Vector3(0f, 0f, 1f);

        var forward = cosPitch * flatForward - sinPitch * worldUp;
        var down0 = -sinPitch * flatForward - cosPitch * worldUp;

        Forward = Vector3.Normalize(forward);
        Right = Vector3.Normalize(cosRoll * flatRight + sinRoll * down0);
        Down = Vector3.Normalize(-sinRoll * flatRight + cosRoll * down0);
    }

    public double FocalLengthPixels(int imageWidth)
        => (imageWidth * 0.5) / Math.Tan(HorizontalFovRadians * 0.5);

    /// <summary>
    /// Projects a world point (x, y, z) in meters into source camera pixel coordinates (u, v).
    /// </summary>
    public bool TryProjectWorldPoint(
        double worldX,
        double worldY,
        double worldZ,
        int imageWidth,
        int imageHeight,
        out double u,
        out double v)
    {
        var delta = new Vector3(
            (float)worldX - Position.X,
            (float)worldY - Position.Y,
            (float)worldZ - Position.Z);

        double zc = Vector3.Dot(delta, Forward);
        if (zc <= 0.05)
        {
            u = 0;
            v = 0;
            return false;
        }

        double xc = Vector3.Dot(delta, Right);
        double yc = Vector3.Dot(delta, Down);

        double xn = xc / zc;
        double yn = yc / zc;
        double r2 = xn * xn + yn * yn;

        // Reject extreme off-axis rays near the 90-degree asymptote.
        if (r2 > 16.0)
        {
            u = 0;
            v = 0;
            return false;
        }

        double distortion = 1.0 + RadialDistortionK1 * r2;
        if (distortion <= 0.2)
        {
            u = 0;
            v = 0;
            return false;
        }

        double f = FocalLengthPixels(imageWidth);
        u = imageWidth * 0.5 + f * xn * distortion;
        v = imageHeight * 0.5 + f * yn * distortion;
        return true;
    }

    /// <summary>
    /// Projects a ground-plane point (Z = 0) into source camera pixel coordinates (u, v).
    /// </summary>
    public bool TryProjectGroundPoint(
        double groundX,
        double groundY,
        int imageWidth,
        int imageHeight,
        out double u,
        out double v)
        => TryProjectWorldPoint(groundX, groundY, 0.0, imageWidth, imageHeight, out u, out v);

    /// <summary>
    /// Computes the normalized world-space ray direction corresponding to source pixel (u, v).
    /// </summary>
    public Vector3 PixelToWorldRay(double u, double v, int imageWidth, int imageHeight)
    {
        double f = FocalLengthPixels(imageWidth);
        double xd = (u - imageWidth * 0.5) / f;
        double yd = (v - imageHeight * 0.5) / f;

        double xn = xd;
        double yn = yd;

        if (Math.Abs(RadialDistortionK1) > 1e-7)
        {
            // Fixed-point inversion of xd = xn * (1 + k1 * r^2)
            for (int iter = 0; iter < 5; iter++)
            {
                double r2 = xn * xn + yn * yn;
                double factor = 1.0 + RadialDistortionK1 * r2;
                if (factor <= 0.2)
                {
                    break;
                }
                xn = xd / factor;
                yn = yd / factor;
            }
        }

        var ray = (float)xn * Right + (float)yn * Down + Forward;
        return Vector3.Normalize(ray);
    }

    /// <summary>
    /// Intersects a camera pixel ray with the Z = 0 ground plane.
    /// </summary>
    public bool TryUnprojectPixelToGround(
        double u,
        double v,
        int imageWidth,
        int imageHeight,
        out double groundX,
        out double groundY)
    {
        var ray = PixelToWorldRay(u, v, imageWidth, imageHeight);
        if (ray.Z >= -1e-5f)
        {
            groundX = 0;
            groundY = 0;
            return false;
        }

        double t = -Position.Z / ray.Z;
        if (t <= 0)
        {
            groundX = 0;
            groundY = 0;
            return false;
        }

        groundX = Position.X + t * ray.X;
        groundY = Position.Y + t * ray.Y;
        return true;
    }
}

/// <summary>
/// 3x3 planar projective homography matrix solved via Direct Linear Transform (DLT).
/// </summary>
public sealed class HomographyMatrix
{
    private readonly double[] _h; // row-major 3x3

    private HomographyMatrix(double[] h)
    {
        _h = h;
    }

    public bool TryTransform(double x, double y, out double outX, out double outY)
    {
        double w = _h[6] * x + _h[7] * y + _h[8];
        if (Math.Abs(w) < 1e-9)
        {
            outX = 0;
            outY = 0;
            return false;
        }

        outX = (_h[0] * x + _h[1] * y + _h[2]) / w;
        outY = (_h[3] * x + _h[4] * y + _h[5]) / w;
        return true;
    }

    /// <summary>
    /// Solves for H mapping each <paramref name="from"/>[i] to <paramref name="to"/>[i] using 4 point pairs.
    /// </summary>
    public static HomographyMatrix? TryCompute(IReadOnlyList<Point2D> from, IReadOnlyList<Point2D> to)
    {
        if (from.Count != 4 || to.Count != 4)
        {
            return null;
        }

        // Solve A * x = b for the 8 unknowns [h0..h7] with h8 = 1.
        double[,] a = new double[8, 9];
        for (int i = 0; i < 4; i++)
        {
            double x = from[i].X;
            double y = from[i].Y;
            double u = to[i].X;
            double v = to[i].Y;

            int r1 = i * 2;
            a[r1, 0] = x;
            a[r1, 1] = y;
            a[r1, 2] = 1.0;
            a[r1, 3] = 0.0;
            a[r1, 4] = 0.0;
            a[r1, 5] = 0.0;
            a[r1, 6] = -u * x;
            a[r1, 7] = -u * y;
            a[r1, 8] = u;

            int r2 = r1 + 1;
            a[r2, 0] = 0.0;
            a[r2, 1] = 0.0;
            a[r2, 2] = 0.0;
            a[r2, 3] = x;
            a[r2, 4] = y;
            a[r2, 5] = 1.0;
            a[r2, 6] = -v * x;
            a[r2, 7] = -v * y;
            a[r2, 8] = v;
        }

        if (!TrySolveLinearSystem(a, 8, out double[] sol))
        {
            return null;
        }

        return new HomographyMatrix([
            sol[0], sol[1], sol[2],
            sol[3], sol[4], sol[5],
            sol[6], sol[7], 1.0
        ]);
    }

    private static bool TrySolveLinearSystem(double[,] augmented, int n, out double[] solution)
    {
        solution = new double[n];

        for (int col = 0; col < n; col++)
        {
            int pivotRow = col;
            double maxAbs = Math.Abs(augmented[col, col]);
            for (int row = col + 1; row < n; row++)
            {
                double val = Math.Abs(augmented[row, col]);
                if (val > maxAbs)
                {
                    maxAbs = val;
                    pivotRow = row;
                }
            }

            if (maxAbs < 1e-11)
            {
                return false;
            }

            if (pivotRow != col)
            {
                for (int k = col; k <= n; k++)
                {
                    (augmented[col, k], augmented[pivotRow, k]) = (augmented[pivotRow, k], augmented[col, k]);
                }
            }

            double pivot = augmented[col, col];
            for (int k = col; k <= n; k++)
            {
                augmented[col, k] /= pivot;
            }

            for (int row = 0; row < n; row++)
            {
                if (row == col)
                {
                    continue;
                }

                double factor = augmented[row, col];
                if (Math.Abs(factor) < 1e-15)
                {
                    continue;
                }

                for (int k = col; k <= n; k++)
                {
                    augmented[row, k] -= factor * augmented[col, k];
                }
            }
        }

        for (int i = 0; i < n; i++)
        {
            solution[i] = augmented[i, n];
        }

        return true;
    }
}

public static class AngleMath
{
    /// <summary>Wraps an angle difference into [-180, 180].</summary>
    public static double WrapDegrees180(double angle)
    {
        double a = (angle + 180.0) % 360.0;
        if (a < 0)
        {
            a += 360.0;
        }
        return a - 180.0;
    }

    /// <summary>Computes compass azimuth in degrees [0, 360) for a ground vector (x = East, y = North).</summary>
    public static double GroundAzimuthDegrees(double groundX, double groundY)
    {
        double deg = Math.Atan2(groundX, groundY) * 180.0 / Math.PI;
        return deg < 0 ? deg + 360.0 : deg;
    }
}
