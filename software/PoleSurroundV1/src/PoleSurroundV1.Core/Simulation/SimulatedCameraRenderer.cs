using System.Numerics;
using PoleSurroundV1.Core.Geometry;
using PoleSurroundV1.Core.Imaging;

namespace PoleSurroundV1.Core.Simulation;

/// <summary>
/// Renders what one camera on the pole would see of <see cref="SimulatedWorld"/>. The static scene is
/// rendered once; each new frame only redraws the moving marker, so this is cheap enough to run four at once.
/// </summary>
public sealed class SimulatedCameraRenderer
{
    private readonly CameraModel _camera;
    private readonly SimulatedWorld _world;
    private readonly byte[] _static;
    private readonly float[] _rays;

    public CameraModel Camera => _camera;

    public SimulatedCameraRenderer(CameraModel camera, SimulatedWorld world)
    {
        _camera = camera;
        _world = world;
        int w = camera.Width, h = camera.Height;
        _static = new byte[w * h * 3];
        _rays = new float[w * h * 3];
        Parallel.For(0, h, j =>
        {
            for (int i = 0; i < w; i++)
            {
                int k = j * w + i;
                var dir = camera.Unproject(i + 0.5, j + 0.5);
                _rays[k * 3] = dir.X;
                _rays[k * 3 + 1] = dir.Y;
                _rays[k * 3 + 2] = dir.Z;
                var (r, g, b) = world.ShadeStatic(camera.Position, dir);
                _static[k * 3] = r;
                _static[k * 3 + 1] = g;
                _static[k * 3 + 2] = b;
            }
        });
    }

    public RgbFrame Render(double timeS)
    {
        var frame = new RgbFrame(_camera.Width, _camera.Height);
        RenderInto(frame, timeS);
        return frame;
    }

    public void RenderInto(RgbFrame frame, double timeS)
    {
        if (frame.Width != _camera.Width || frame.Height != _camera.Height)
            throw new ArgumentException("Frame size does not match the camera.", nameof(frame));
        Buffer.BlockCopy(_static, 0, frame.Data, 0, _static.Length);
        if (!_world.ShowMarker)
            return;

        // Find the marker's footprint on the image, then ray-test only those pixels.
        var center = _world.MarkerCenter(timeS);
        float r = SimulatedWorld.MarkerRadiusM;
        double minU = double.MaxValue, minV = double.MaxValue, maxU = double.MinValue, maxV = double.MinValue;
        bool any = false;
        foreach (var offset in BoundingOffsets(r))
        {
            if (!_camera.TryProjectUnbounded(center + offset, out var u, out var v))
                continue;
            any = true;
            minU = Math.Min(minU, u); maxU = Math.Max(maxU, u);
            minV = Math.Min(minV, v); maxV = Math.Max(maxV, v);
        }
        if (!any || maxU < 0 || maxV < 0 || minU > _camera.Width || minV > _camera.Height)
            return;
        minU = Math.Max(minU, -1); minV = Math.Max(minV, -1);
        maxU = Math.Min(maxU, _camera.Width + 1); maxV = Math.Min(maxV, _camera.Height + 1);

        int pad = 3;
        int x0 = Math.Max(0, (int)minU - pad), x1 = Math.Min(_camera.Width - 1, (int)maxU + pad);
        int y0 = Math.Max(0, (int)minV - pad), y1 = Math.Min(_camera.Height - 1, (int)maxV + pad);
        var origin = _camera.Position;
        for (int j = y0; j <= y1; j++)
        {
            for (int i = x0; i <= x1; i++)
            {
                int k = j * _camera.Width + i;
                var dir = new Vector3(_rays[k * 3], _rays[k * 3 + 1], _rays[k * 3 + 2]);
                double t = _world.MarkerHit(origin, dir, timeS, out var n);
                if (double.IsInfinity(t))
                    continue;
                var (cr, cg, cb) = SimulatedWorld.MarkerColor(n);
                frame.Data[k * 3] = cr;
                frame.Data[k * 3 + 1] = cg;
                frame.Data[k * 3 + 2] = cb;
            }
        }
    }

    private static IEnumerable<Vector3> BoundingOffsets(float r)
    {
        foreach (var x in new[] { -r, r })
            foreach (var y in new[] { -r, r })
                foreach (var z in new[] { -r, r })
                    yield return new Vector3(x, y, z);
    }
}
