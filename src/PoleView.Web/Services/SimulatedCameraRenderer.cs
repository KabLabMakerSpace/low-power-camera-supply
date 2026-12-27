using PoleView.Web.Models;

namespace PoleView.Web.Services;

/// <summary>
/// Renders realistic 3D perspective frames for a pole-mounted camera observing a shared ground world
/// (yard, 2m ground grid, driveway, walkway, corner calibration pads, and moving targets circling the pole).
/// Uses the exact inverse ray-plane geometry of <see cref="CameraPose"/> so stitched views align accurately.
/// </summary>
public sealed class SimulatedCameraRenderer
{
    private readonly int _width;
    private readonly int _height;
    private readonly string _cameraLabel;
    private readonly Rgb24[] _staticBackground;
    private readonly float[] _groundX;
    private readonly float[] _groundY;
    private readonly bool[] _isGround;

    public SimulatedCameraRenderer(CameraConfig camera, int width, int height)
    {
        _width = width;
        _height = height;
        _cameraLabel = $"{camera.Name.ToUpperInvariant()}  SIM";

        int total = width * height;
        _staticBackground = new Rgb24[total];
        _groundX = new float[total];
        _groundY = new float[total];
        _isGround = new bool[total];

        var pose = new CameraPose(camera);
        PrecomputeStaticScene(pose);
    }

    private void PrecomputeStaticScene(CameraPose pose)
    {
        Parallel.For(0, _height, py =>
        {
            int rowBase = py * _width;
            for (int px = 0; px < _width; px++)
            {
                int idx = rowBase + px;
                var ray = pose.PixelToWorldRay(px + 0.5, py + 0.5, _width, _height);

                if (ray.Z >= -0.005f)
                {
                    // Sky gradient above horizon.
                    _isGround[idx] = false;
                    float skyT = Math.Clamp(ray.Z * 2.4f, 0f, 1f);
                    byte r = (byte)(140 - skyT * 85);
                    byte g = (byte)(185 - skyT * 65);
                    byte b = (byte)(220 - skyT * 20);
                    _staticBackground[idx] = new Rgb24(r, g, b);
                    continue;
                }

                double t = -pose.Position.Z / ray.Z;
                double gx = pose.Position.X + t * ray.X;
                double gy = pose.Position.Y + t * ray.Y;

                _isGround[idx] = true;
                _groundX[idx] = (float)gx;
                _groundY[idx] = (float)gy;

                _staticBackground[idx] = SampleStaticGround(gx, gy);
            }
        });
    }

    private static Rgb24 SampleStaticGround(double gx, double gy)
    {
        double dist = Math.Sqrt(gx * gx + gy * gy);

        // Distant horizon fog fade beyond 16 m.
        if (dist > 32.0)
        {
            return new Rgb24(122, 158, 178);
        }

        // Base lawn color with subtle checkerboard grass mowing stripes.
        int stripe = (int)Math.Floor(gx * 0.5) & 1;
        double r = stripe == 0 ? 58 : 66;
        double g = stripe == 0 ? 106 : 116;
        double b = stripe == 0 ? 54 : 60;

        // Gravel / asphalt driveway running East-West south of the pole (Y in [-5.8, -3.0]).
        if (gy >= -5.8 && gy <= -3.0)
        {
            r = 88;
            g = 92;
            b = 98;
            if (Math.Abs(gy - (-5.8)) < 0.10 || Math.Abs(gy - (-3.0)) < 0.10)
            {
                r = 165;
                g = 168;
                b = 172;
            }
            // Center dashed stripe on driveway
            else if (Math.Abs(gy - (-4.4)) < 0.06 && ((int)Math.Floor(gx + 100.0) & 1) == 0)
            {
                r = 212;
                g = 190;
                b = 95;
            }
        }

        // Concrete walkway heading North from pole (X in [-0.75, 0.75], Y in [0.9, 9.5]).
        if (Math.Abs(gx) <= 0.75 && gy >= 0.9 && gy <= 9.5)
        {
            r = 156;
            g = 154;
            b = 148;
            if (Math.Abs(gx) > 0.67)
            {
                r = 122;
                g = 120;
                b = 116;
            }
        }

        // Patio slab on the West side (X in [-6.5, -2.5], Y in [0.5, 4.5]).
        if (gx >= -6.5 && gx <= -2.5 && gy >= 0.5 && gy <= 4.5)
        {
            bool paverSeam = Math.Abs(gx - Math.Round(gx * 2.0) / 2.0) < 0.03 ||
                             Math.Abs(gy - Math.Round(gy * 2.0) / 2.0) < 0.03;
            r = paverSeam ? 115 : 148;
            g = paverSeam ? 108 : 136;
            b = paverSeam ? 100 : 124;
        }

        // Garden bed on the East side (X in [3.2, 6.8], Y in [-1.5, 2.5]).
        if (gx >= 3.2 && gx <= 6.8 && gy >= -1.5 && gy <= 2.5)
        {
            bool border = gx < 3.38 || gx > 6.62 || gy < -1.32 || gy > 2.32;
            r = border ? 132 : 76;
            g = border ? 102 : 62;
            b = border ? 74 : 46;
        }

        // Subtle 2-meter world coordinate grid for visual verification of orthographic rectification.
        double modX = Math.Abs(gx - Math.Round(gx / 2.0) * 2.0);
        double modY = Math.Abs(gy - Math.Round(gy / 2.0) * 2.0);
        if (modX < 0.035 || modY < 0.035)
        {
            r = r * 0.72 + 225 * 0.28;
            g = g * 0.72 + 235 * 0.28;
            b = b * 0.72 + 245 * 0.28;
        }

        // Four diagonal seam calibration pads at (+/-4.0m, +/-4.0m) so overlap alignment is immediately visible.
        CheckCalibrationPad(gx, gy, 4.0, 4.0, 235, 75, 75, ref r, ref g, ref b);     // NE red
        CheckCalibrationPad(gx, gy, 4.0, -4.0, 240, 200, 60, ref r, ref g, ref b);   // SE yellow
        CheckCalibrationPad(gx, gy, -4.0, -4.0, 56, 205, 225, ref r, ref g, ref b);  // SW cyan
        CheckCalibrationPad(gx, gy, -4.0, 4.0, 205, 95, 235, ref r, ref g, ref b);   // NW magenta

        // Distance haze beyond 14 m.
        if (dist > 14.0)
        {
            double haze = Math.Clamp((dist - 14.0) / 18.0, 0.0, 0.85);
            r = r * (1.0 - haze) + 122 * haze;
            g = g * (1.0 - haze) + 158 * haze;
            b = b * (1.0 - haze) + 178 * haze;
        }

        return new Rgb24(
            (byte)Math.Clamp(r, 0, 255),
            (byte)Math.Clamp(g, 0, 255),
            (byte)Math.Clamp(b, 0, 255));
    }

    private static void CheckCalibrationPad(
        double gx,
        double gy,
        double cx,
        double cy,
        double pr,
        double pg,
        double pb,
        ref double r,
        ref double g,
        ref double b)
    {
        double dx = gx - cx;
        double dy = gy - cy;
        double d2 = dx * dx + dy * dy;
        if (d2 <= 0.30 * 0.30)
        {
            bool ring = d2 >= 0.20 * 0.20;
            r = ring ? 245 : pr;
            g = ring ? 245 : pg;
            b = ring ? 245 : pb;
        }
    }

    /// <summary>
    /// Renders an animated perspective camera frame at the given wall-clock time in seconds.
    /// </summary>
    public CameraFrame RenderFrame(double elapsedSeconds, int jpegQuality = 80)
    {
        var pixels = new Rgb24[_staticBackground.Length];
        Array.Copy(_staticBackground, pixels, _staticBackground.Length);

        // Moving target 1: orange-red rover circling the pole at radius 3.4 m.
        double angle1 = elapsedSeconds * 0.45;
        float t1x = (float)(3.4 * Math.Sin(angle1));
        float t1y = (float)(3.4 * Math.Cos(angle1));
        const float t1RadiusSq = 0.48f * 0.48f;
        const float t1CoreSq = 0.26f * 0.26f;

        // Moving target 2: sky-blue walker moving in the opposite direction at radius 6.2 m.
        double angle2 = -elapsedSeconds * 0.28 + 1.2;
        float t2x = (float)(6.2 * Math.Sin(angle2));
        float t2y = (float)(6.2 * Math.Cos(angle2));
        const float t2RadiusSq = 0.42f * 0.42f;
        const float t2CoreSq = 0.22f * 0.22f;

        var roverOuter = new Rgb24(239, 68, 68);
        var roverInner = new Rgb24(254, 215, 170);
        var walkerOuter = new Rgb24(37, 99, 235);
        var walkerInner = new Rgb24(191, 219, 254);

        for (int i = 0; i < pixels.Length; i++)
        {
            if (!_isGround[i])
            {
                continue;
            }

            float gx = _groundX[i];
            float gy = _groundY[i];

            float dx1 = gx - t1x;
            float dy1 = gy - t1y;
            float d1 = dx1 * dx1 + dy1 * dy1;
            if (d1 <= t1RadiusSq)
            {
                pixels[i] = d1 <= t1CoreSq ? roverInner : roverOuter;
                continue;
            }

            float dx2 = gx - t2x;
            float dy2 = gy - t2y;
            float d2 = dx2 * dx2 + dy2 * dy2;
            if (d2 <= t2RadiusSq)
            {
                pixels[i] = d2 <= t2CoreSq ? walkerInner : walkerOuter;
            }
        }

        // Camera corner HUD label (placed near top-left sky area so it does not pollute ground stitching).
        PixelDrawing.DrawTextWithBadge(
            pixels,
            _width,
            _height,
            10,
            10,
            _cameraLabel,
            new Rgb24(241, 245, 249),
            new Rgb24(15, 23, 42),
            0.72f,
            scale: 1,
            padding: 4);

        byte[] jpeg = CameraFrame.EncodeJpeg(pixels, _width, _height, jpegQuality);
        return new CameraFrame(_width, _height, pixels, jpeg, DateTimeOffset.UtcNow);
    }
}
