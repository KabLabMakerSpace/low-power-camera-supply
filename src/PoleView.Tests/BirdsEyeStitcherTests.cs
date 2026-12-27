using PoleView.Web.Models;
using PoleView.Web.Services;

namespace PoleView.Tests;

public sealed class BirdsEyeStitcherTests
{
    [Fact]
    public void Stitch_FourSimulatedCameras_AlignsDiagonalCalibrationPadsAcrossSeams()
    {
        var config = BirdsEyeConfig.CreateDefault();
        config.OutputWidth = 400;
        config.OutputHeight = 400;
        config.CaptureWidth = 480;
        config.CaptureHeight = 270;
        config.ShowCompassOverlay = false;
        config.ShowRangeRings = false;
        config.ShowSeamGuides = false;

        var frames = config.Cameras
            .Select(cam => new SimulatedCameraRenderer(cam, config.CaptureWidth, config.CaptureHeight).RenderFrame(0.0))
            .ToArray();

        var stitcher = new BirdsEyeStitcher(config);
        var stitched = stitcher.Stitch(frames, out double stitchMs);

        Assert.Equal(400, stitched.Width);
        Assert.Equal(400, stitched.Height);
        Assert.True(stitchMs >= 0);
        Assert.True(stitched.JpegBytes.Length > 1000);
        Assert.Equal(0xFF, stitched.JpegBytes[0]);
        Assert.Equal(0xD8, stitched.JpegBytes[1]);

        // Helper to sample ground point (gx, gy) in meters on the 400x400 output covering [-10m, +10m].
        Rgb24 SampleGround(double gx, double gy)
        {
            double metersPerPixel = (2.0 * config.CoverageRadiusMeters) / config.OutputWidth;
            int px = (int)Math.Floor(gx / metersPerPixel + config.OutputWidth * 0.5);
            int py = (int)Math.Floor(config.OutputHeight * 0.5 - gy / metersPerPixel);
            return stitched.Pixels[py * stitched.Width + px];
        }

        // NE (+4, +4) is the red calibration pad on the North/East seam.
        var ne = SampleGround(4.0, 4.0);
        Assert.True(ne.R > 180 && ne.R > ne.G + 80 && ne.R > ne.B + 80, $"Expected red NE pad, got {ne}");

        // SE (+4, -4) is the yellow calibration pad on the East/South seam.
        var se = SampleGround(4.0, -4.0);
        Assert.True(se.R > 180 && se.G > 150 && se.B < 120, $"Expected yellow SE pad, got {se}");

        // SW (-4, -4) is the cyan calibration pad on the South/West seam.
        var sw = SampleGround(-4.0, -4.0);
        Assert.True(sw.G > 160 && sw.B > 170 && sw.R < 120, $"Expected cyan SW pad, got {sw}");

        // NW (-4, +4) is the magenta calibration pad on the West/North seam.
        var nw = SampleGround(-4.0, 4.0);
        Assert.True(nw.R > 160 && nw.B > 180 && nw.R > nw.G + 50, $"Expected magenta NW pad, got {nw}");
    }

    [Fact]
    public void Stitch_OneCameraOffline_StillProducesValidFrame()
    {
        var config = BirdsEyeConfig.CreateDefault();
        config.OutputWidth = 320;
        config.OutputHeight = 320;
        config.CaptureWidth = 320;
        config.CaptureHeight = 180;

        var frames = new CameraFrame?[4];
        for (int i = 0; i < 4; i++)
        {
            frames[i] = i == 2
                ? null // South camera offline
                : new SimulatedCameraRenderer(config.Cameras[i], config.CaptureWidth, config.CaptureHeight).RenderFrame(1.0);
        }

        var stitcher = new BirdsEyeStitcher(config);
        var stitched = stitcher.Stitch(frames, out _);

        Assert.Equal(320, stitched.Width);
        Assert.Equal(320, stitched.Height);
        Assert.NotEmpty(stitched.JpegBytes);
    }

    [Fact]
    public void Stitch_DynamicResolutionChange_RebuildsLookupTableWithoutError()
    {
        var config = BirdsEyeConfig.CreateDefault();
        config.OutputWidth = 280;
        config.OutputHeight = 280;
        config.CaptureWidth = 320;
        config.CaptureHeight = 180;

        var stitcher = new BirdsEyeStitcher(config);

        // Feed a camera frame with a different resolution than CaptureWidth x CaptureHeight.
        var mismatchedFrames = config.Cameras
            .Select((cam, idx) =>
            {
                int w = idx == 0 ? 400 : 320;
                int h = idx == 0 ? 225 : 180;
                return new SimulatedCameraRenderer(cam, w, h).RenderFrame(0.5);
            })
            .ToArray();

        var stitched = stitcher.Stitch(mismatchedFrames, out _);
        Assert.Equal(280, stitched.Width);
        Assert.Equal(280, stitched.Height);
    }
}
