using System.Numerics;
using PoleSurroundV1.Core.Configuration;
using PoleSurroundV1.Core.Geometry;
using PoleSurroundV1.Core.Imaging;
using PoleSurroundV1.Core.Simulation;
using PoleSurroundV1.Core.Stitching;

namespace PoleSurroundV1.Tests;

public class StitchingTests
{
    [Fact]
    public void Four_cameras_90_degrees_apart_cover_the_whole_horizon()
    {
        var models = TestRig.Models(TestRig.Cameras());
        var band = new PanoramaOptions { Width = 720, Height = 40, MinElevationDeg = -20, MaxElevationDeg = 5, SceneDistanceM = 8 };
        var lut = StitchLutBuilder.BuildPanorama(models, band, 0, 0.12);

        Assert.Equal(1.0, lut.Coverage(), 3);
        Assert.InRange(lut.OverlapShare(), 0.15, 0.6);
    }

    [Fact]
    public void Three_cameras_leave_a_gap_behind_the_missing_one()
    {
        var cams = TestRig.Cameras().Where(c => c.Id != "back").ToList();
        var band = new PanoramaOptions { Width = 720, Height = 40, MinElevationDeg = -20, MaxElevationDeg = 5, SceneDistanceM = 8 };
        var lut = StitchLutBuilder.BuildPanorama(TestRig.Models(cams), band, 0, 0.12);

        // Middle of the strip is the front; its edges are the back.
        Assert.NotEqual(StitchLut.None, lut.Cam0[20 * 720 + 360]);
        Assert.Equal(StitchLut.None, lut.Cam0[20 * 720 + 0]);
        Assert.True(lut.Coverage() < 0.95);
    }

    [Fact]
    public void Top_down_puts_the_stud_face_at_the_top()
    {
        var o = new TopDownOptions { SizePx = 200, RangeM = 5 };
        var (x, y) = StitchLutBuilder.TopDownGroundPoint(o, 0, 100, 0);
        Assert.Equal(0, x, 3);
        Assert.Equal(5, y, 3);

        var (rx, ry) = StitchLutBuilder.TopDownGroundPoint(o, 0, 200, 100);
        Assert.Equal(5, rx, 3);
        Assert.Equal(0, ry, 3);
    }

    [Fact]
    public void North_up_rotates_the_top_down_view_by_the_rig_heading()
    {
        // Stud face points east (90). North is then 90 degrees counter-clockwise of the front: rig -X.
        var o = new TopDownOptions { SizePx = 200, RangeM = 5, NorthUp = true };
        var (x, y) = StitchLutBuilder.TopDownGroundPoint(o, 90, 100, 0);
        Assert.Equal(-5, x, 3);
        Assert.Equal(0, y, 3);
    }

    [Fact]
    public void Panorama_centre_follows_north_up()
    {
        Assert.Equal(0, StitchLutBuilder.PanoramaCenterYaw(new PanoramaOptions(), 120));
        Assert.Equal(-120, StitchLutBuilder.PanoramaCenterYaw(new PanoramaOptions { NorthUp = true }, 120));
    }

    [Fact]
    public void Top_down_marks_the_pole_and_maps_front_ground_to_the_front_camera()
    {
        var models = TestRig.Models(TestRig.Cameras());
        var o = new TopDownOptions { SizePx = 240, RangeM = 6, PoleMarkerRadiusM = 0.2 };
        var lut = StitchLutBuilder.BuildTopDown(models, o, 0, 0.12);

        Assert.Equal(StitchLut.Pole, lut.Cam0[120 * 240 + 120]);
        // 4 m straight ahead of the stud face: row 120 - 4/6*120 = 40.
        int ahead = 40 * 240 + 120;
        Assert.Equal(0, lut.Cam0[ahead]);
        Assert.Equal(StitchLut.None, lut.Cam1[ahead]);
    }

    [Fact]
    public void Stitched_simulation_matches_the_yard_seen_from_the_pole()
    {
        var o = TestRig.Options();
        var models = TestRig.Models(o.Cameras);
        var world = new SimulatedWorld(o.Simulation);
        var frames = models.Select(m => (RgbFrame?)new SimulatedCameraRenderer(m, world).Render(0)).ToList();

        double good = StitchError(models, frames, o, world);

        // Aim one camera 4 degrees off in the stitcher only: the error should clearly grow.
        var off = o.Cameras.Select(c => c.Id == "right" ? new CameraCalibration { YawDeg = 94 }.ApplyTo(c) : c).ToList();
        double bad = StitchError(TestRig.Models(off), frames, o, world);

        Assert.True(good < 14, $"mean error {good:0.0} per channel");
        Assert.True(bad > good * 1.4, $"misaligned {bad:0.0} vs aligned {good:0.0}");
    }

    [Fact]
    public void Missing_camera_frame_leaves_only_its_own_area_dark()
    {
        var o = TestRig.Options();
        var models = TestRig.Models(o.Cameras);
        var world = new SimulatedWorld(o.Simulation);
        var frames = models.Select(m => (RgbFrame?)new SimulatedCameraRenderer(m, world).Render(0)).ToList();
        frames[2] = null; // back camera offline

        var lut = StitchLutBuilder.BuildPanorama(models, o.Panorama, 0, o.FeatherFraction);
        var output = new RgbFrame(lut.Width, lut.Height);
        Stitcher.Render(lut, frames, output);

        int row = lut.Height / 2;
        Assert.False(IsUnseen(output.GetPixel(lut.Width / 2, row))); // front
        Assert.True(IsUnseen(output.GetPixel(2, row)));                // straight back
    }

    [Fact]
    public void Frames_of_the_wrong_size_are_ignored()
    {
        var models = TestRig.Models(TestRig.Cameras());
        var lut = StitchLutBuilder.BuildPanorama(models, new PanoramaOptions { Width = 120, Height = 30 }, 0, 0.12);
        var wrong = Enumerable.Repeat<RgbFrame?>(new RgbFrame(64, 36), 4).ToList();
        var output = new RgbFrame(120, 30);
        Stitcher.Render(lut, wrong, output);
        Assert.True(IsUnseen(output.GetPixel(60, 15)));
    }

    private static bool IsUnseen((byte R, byte G, byte B) p) =>
        p == Stitcher.NoCoverageColor || p == Stitcher.NoCoverageStripe;

    /// <summary>Mean per-channel difference between the stitched strip and a direct render from the pole centre.</summary>
    private static double StitchError(List<CameraModel> models, IReadOnlyList<RgbFrame?> frames, PoleRigOptions o, SimulatedWorld world)
    {
        var p = o.Panorama;
        var lut = StitchLutBuilder.BuildPanorama(models, p, 0, o.FeatherFraction);
        var output = new RgbFrame(lut.Width, lut.Height);
        Stitcher.Render(lut, frames, output);

        var eye = StitchLutBuilder.EyeFor(models);
        double total = 0;
        long count = 0;
        for (int j = 0; j < p.Height; j++)
        {
            double elev = p.MaxElevationDeg - (j + 0.5) / p.Height * (p.MaxElevationDeg - p.MinElevationDeg);
            for (int i = 0; i < p.Width; i++)
            {
                if (lut.Cam0[j * p.Width + i] < 0)
                    continue;
                double az = -180 + (i + 0.5) / p.Width * 360;
                var point = SceneModel.Intersect(eye, SceneModel.Direction(az, elev), p.SceneDistanceM);
                var expected = world.ShadeStatic(eye, Vector3.Normalize(point - eye));
                var actual = output.GetPixel(i, j);
                total += Math.Abs(expected.R - actual.R) + Math.Abs(expected.G - actual.G) + Math.Abs(expected.B - actual.B);
                count += 3;
            }
        }
        return total / count;
    }
}
