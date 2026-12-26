using System.Numerics;
using PoleSurroundV1.Core.Configuration;
using PoleSurroundV1.Core.Geometry;

namespace PoleSurroundV1.Tests;

public class CameraModelTests
{
    [Theory]
    [InlineData(LensModel.Equidistant, 0.0, 0.0)]
    [InlineData(LensModel.Equidistant, -0.05, 0.01)]
    [InlineData(LensModel.Rectilinear, 0.0, 0.0)]
    [InlineData(LensModel.Rectilinear, -0.2, 0.03)]
    public void Unproject_then_project_returns_the_same_pixel(LensModel lens, double k1, double k2)
    {
        var options = TestRig.Camera("c", 37, 0.1);
        options.Lens = lens;
        options.HfovDeg = lens == LensModel.Rectilinear ? 100 : 114;
        options.K1 = k1;
        options.K2 = k2;
        options.RollDeg = 4;
        var cam = new CameraModel(options, 640, 360);

        foreach (var (u, v) in new[] { (320.0, 180.0), (10.5, 12.5), (630.0, 350.0), (100.0, 300.0), (500.0, 40.0) })
        {
            var dir = cam.Unproject(u, v);
            Assert.True(cam.TryProjectDirection(dir, out var pu, out var pv), $"({u},{v}) did not project back");
            Assert.Equal(u, pu, 2);
            Assert.Equal(v, pv, 2);
        }
    }

    [Theory]
    [InlineData(0, 0, 5)]
    [InlineData(90, 5, 0)]
    [InlineData(180, 0, -5)]
    [InlineData(270, -5, 0)]
    public void Yaw_turns_clockwise_from_the_stud_face(double yaw, float x, float y)
    {
        var options = TestRig.Camera("c", yaw, 0);
        options.TiltDeg = 0;
        var cam = new CameraModel(options, 640, 360);

        Assert.True(cam.TryProject(new Vector3(x, y, 1.5f), out var u, out var v));
        Assert.Equal(320, u, 1);
        Assert.Equal(180, v, 1);
    }

    [Fact]
    public void Right_of_the_camera_lands_on_the_right_of_the_image_and_down_lands_lower()
    {
        var options = TestRig.Camera("c", 0, 0);
        options.TiltDeg = 0;
        var cam = new CameraModel(options, 640, 360);

        Assert.True(cam.TryProject(new Vector3(1, 5, 1.5f), out var uRight, out _));
        Assert.True(cam.TryProject(new Vector3(0, 5, 0.5f), out _, out var vLow));
        Assert.True(uRight > 320);
        Assert.True(vLow > 180);
    }

    [Fact]
    public void Negative_tilt_puts_ground_ahead_in_the_middle_of_the_image()
    {
        var options = TestRig.Camera("c", 0, 0);
        options.TiltDeg = -30;
        options.HeightM = 1.5;
        var cam = new CameraModel(options, 640, 360);
        float ahead = (float)(1.5 / Math.Tan(30 * Math.PI / 180));

        Assert.True(cam.TryProject(new Vector3(0, ahead, 0), out var u, out var v));
        Assert.Equal(320, u, 1);
        Assert.Equal(180, v, 1);
    }

    [Fact]
    public void Camera_sits_on_its_mount_radius_in_the_yaw_direction()
    {
        var cam = new CameraModel(TestRig.Camera("c", 90, 0.1), 640, 360);
        Assert.Equal(0.1f, cam.Position.X, 4);
        Assert.Equal(0f, cam.Position.Y, 4);
        Assert.Equal(1.5f, cam.Position.Z, 4);
    }

    [Fact]
    public void Default_wyze_lens_gives_about_130_degrees_diagonal()
    {
        // Wyze lists the v3 at 130 degrees; 114 horizontal on an equidistant lens matches that diagonally.
        var cam = new CameraModel(TestRig.Camera("c", 0), 1920, 1080);
        double diagonal = 2 * cam.MaxAngleRad * 180 / Math.PI;
        Assert.InRange(diagonal, 128, 133);
    }

    [Fact]
    public void Points_behind_the_camera_are_not_visible()
    {
        var cam = new CameraModel(TestRig.Camera("c", 0, 0), 640, 360);
        Assert.False(cam.TryProject(new Vector3(0, -5, 1.5f), out _, out _));
    }
}
