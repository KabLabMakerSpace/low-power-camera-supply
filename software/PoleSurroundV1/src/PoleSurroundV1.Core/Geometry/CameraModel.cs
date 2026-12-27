using System.Numerics;
using PoleSurroundV1.Core.Configuration;

namespace PoleSurroundV1.Core.Geometry;

/// <summary>
/// One camera's position, aim and lens, in rig coordinates.
/// </summary>
/// <remarks>
/// Rig coordinates match the OpenSCAD files: origin on the T-post centreline at ground level,
/// +Y out of the stud face ("front", yaw 0), +X to the right when you stand behind the post facing front,
/// +Z up, metres. Yaw turns clockwise seen from above, so yaw 90 looks along +X.
/// Pixel coordinates are continuous with pixel (i, j) centred at (i + 0.5, j + 0.5); v grows downward.
/// </remarks>
public sealed class CameraModel
{
    private const double Deg = Math.PI / 180.0;

    public string Id { get; }
    public int Width { get; }
    public int Height { get; }
    public LensModel Lens { get; }
    public Vector3 Position { get; }
    public Vector3 Right { get; }
    public Vector3 Up { get; }
    public Vector3 Forward { get; }

    /// <summary>Focal length in pixels.</summary>
    public double Focal { get; }
    public double Cx { get; }
    public double Cy { get; }
    public double K1 { get; }
    public double K2 { get; }

    /// <summary>Largest view angle off the optical axis that still lands on the image (its corners).</summary>
    public double MaxAngleRad { get; }

    public CameraModel(CameraOptions options, int width, int height)
    {
        Id = options.Id;
        Width = width;
        Height = height;
        Lens = options.Lens;
        K1 = options.K1;
        K2 = options.K2;
        Cx = width / 2.0;
        Cy = height / 2.0;

        var halfFov = options.HfovDeg * Deg / 2.0;
        Focal = Lens == LensModel.Equidistant ? (width / 2.0) / halfFov : (width / 2.0) / Math.Tan(halfFov);

        double yaw = options.YawDeg * Deg, tilt = options.TiltDeg * Deg, roll = options.RollDeg * Deg;
        var forward = new Vector3(
            (float)(Math.Sin(yaw) * Math.Cos(tilt)),
            (float)(Math.Cos(yaw) * Math.Cos(tilt)),
            (float)Math.Sin(tilt));
        var right = new Vector3((float)Math.Cos(yaw), (float)-Math.Sin(yaw), 0f);
        var up = Vector3.Cross(right, forward);

        // Roll turns the image clockwise as seen by the camera (positive = horizon tips right-side down).
        var cr = (float)Math.Cos(roll);
        var sr = (float)Math.Sin(roll);
        Right = Vector3.Normalize(right * cr - up * sr);
        Up = Vector3.Normalize(up * cr + right * sr);
        Forward = Vector3.Normalize(forward);

        Position = new Vector3(
            (float)(options.MountRadiusM * Math.Sin(yaw)),
            (float)(options.MountRadiusM * Math.Cos(yaw)),
            (float)options.HeightM);

        var cornerRadiusPx = Math.Sqrt(Cx * Cx + Cy * Cy);
        MaxAngleRad = Lens == LensModel.Equidistant
            ? Math.Min(InvertDistortion(cornerRadiusPx / Focal), Math.PI * 0.95)
            : Math.Atan(InvertDistortion(cornerRadiusPx / Focal));
    }

    /// <summary>Projects a rig-space point into the image. Returns false if it is behind the lens or off the image.</summary>
    public bool TryProject(Vector3 worldPoint, out double u, out double v) =>
        TryProjectDirection(worldPoint - Position, out u, out v);

    /// <summary>Projects a direction (from the lens) into the image.</summary>
    public bool TryProjectDirection(Vector3 direction, out double u, out double v) =>
        ProjectCore(direction, MaxAngleRad, out u, out v)
        && u >= 0 && u <= Width && v >= 0 && v <= Height;

    /// <summary>
    /// Projects a rig-space point even if it lands outside the image (used to find footprints of objects
    /// that are partly in view). Returns false only for points behind the lens.
    /// </summary>
    public bool TryProjectUnbounded(Vector3 worldPoint, out double u, out double v) =>
        ProjectCore(worldPoint - Position, Lens == LensModel.Equidistant ? Math.PI * 0.95 : Math.PI / 2, out u, out v);

    private bool ProjectCore(Vector3 direction, double maxAngle, out double u, out double v)
    {
        double xc = Vector3.Dot(direction, Right);
        double yc = Vector3.Dot(direction, Up);
        double zc = Vector3.Dot(direction, Forward);
        u = v = double.NaN;

        double px, py;
        if (Lens == LensModel.Rectilinear)
        {
            if (zc <= 1e-6)
                return false;
            double x = xc / zc, y = yc / zc;
            double r2 = x * x + y * y;
            if (Math.Atan(Math.Sqrt(r2)) > maxAngle + 1e-9)
                return false;
            double s = 1 + K1 * r2 + K2 * r2 * r2;
            px = x * s;
            py = y * s;
        }
        else
        {
            double rho = Math.Sqrt(xc * xc + yc * yc);
            double theta = Math.Atan2(rho, zc);
            if (theta > maxAngle + 1e-9)
                return false;
            if (rho < 1e-12)
            {
                px = py = 0;
            }
            else
            {
                double t2 = theta * theta;
                double thetaD = theta * (1 + K1 * t2 + K2 * t2 * t2);
                px = thetaD * xc / rho;
                py = thetaD * yc / rho;
            }
        }

        u = Cx + Focal * px;
        v = Cy - Focal * py;
        return true;
    }

    /// <summary>Unit direction, in rig space, of the ray through image point (u, v).</summary>
    public Vector3 Unproject(double u, double v)
    {
        double px = (u - Cx) / Focal;
        double py = (Cy - v) / Focal;
        double rd = Math.Sqrt(px * px + py * py);
        double xc, yc, zc;
        if (rd < 1e-12)
        {
            xc = 0; yc = 0; zc = 1;
        }
        else if (Lens == LensModel.Rectilinear)
        {
            double r = InvertDistortion(rd);
            xc = px / rd * r;
            yc = py / rd * r;
            zc = 1;
        }
        else
        {
            double theta = InvertDistortion(rd);
            double s = Math.Sin(theta);
            xc = px / rd * s;
            yc = py / rd * s;
            zc = Math.Cos(theta);
        }

        var dir = Right * (float)xc + Up * (float)yc + Forward * (float)zc;
        return Vector3.Normalize(dir);
    }

    /// <summary>Solves r * (1 + k1 r^2 + k2 r^4) = distorted for r.</summary>
    private double InvertDistortion(double distorted)
    {
        if (K1 == 0 && K2 == 0)
            return distorted;
        double r = distorted;
        for (int i = 0; i < 20; i++)
        {
            double r2 = r * r;
            double f = r * (1 + K1 * r2 + K2 * r2 * r2) - distorted;
            double df = 1 + 3 * K1 * r2 + 5 * K2 * r2 * r2;
            if (Math.Abs(df) < 1e-9)
                break;
            double step = f / df;
            r -= step;
            if (Math.Abs(step) < 1e-12)
                break;
        }
        return r;
    }
}
