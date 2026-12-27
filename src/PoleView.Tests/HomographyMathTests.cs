using PoleView.Web.Models;
using PoleView.Web.Services;

namespace PoleView.Tests;

public sealed class HomographyMathTests
{
    [Theory]
    [InlineData(0.0, 0.0, 4.0)]     // North camera sees +Y
    [InlineData(90.0, 4.0, 0.0)]    // East camera sees +X
    [InlineData(180.0, 0.0, -4.0)]  // South camera sees -Y
    [InlineData(270.0, -4.0, 0.0)]  // West camera sees -X
    public void CameraPose_ProjectAndUnproject_RoundTripsAccurately(double azimuth, double gx, double gy)
    {
        var cam = new CameraConfig
        {
            AzimuthDegrees = azimuth,
            MountHeightMeters = 2.4,
            RadialOffsetMeters = 0.08,
            TiltDownDegrees = 38.0,
            HorizontalFovDegrees = 110.0,
            RadialDistortionK1 = -0.08
        };

        var pose = new CameraPose(cam);
        const int w = 640;
        const int h = 360;

        bool projected = pose.TryProjectGroundPoint(gx, gy, w, h, out double u, out double v);
        Assert.True(projected);
        Assert.InRange(u, 0, w);
        Assert.InRange(v, 0, h);

        bool unprojected = pose.TryUnprojectPixelToGround(u, v, w, h, out double rx, out double ry);
        Assert.True(unprojected);
        Assert.Equal(gx, rx, precision: 3);
        Assert.Equal(gy, ry, precision: 3);
    }

    [Fact]
    public void CameraPose_PointBehindCamera_ReturnsFalse()
    {
        var cam = new CameraConfig
        {
            AzimuthDegrees = 0.0,
            MountHeightMeters = 2.4,
            TiltDownDegrees = 35.0
        };
        var pose = new CameraPose(cam);

        bool projected = pose.TryProjectGroundPoint(0.0, -5.0, 640, 360, out _, out _);
        Assert.False(projected);
    }

    [Fact]
    public void HomographyMatrix_RecoversExactFourPointMapping()
    {
        var ground = new List<Point2D>
        {
            new(-3.0, 6.0),
            new(3.0, 6.0),
            new(1.5, 1.5),
            new(-1.5, 1.5)
        };
        var image = new List<Point2D>
        {
            new(0.20, 0.30),
            new(0.80, 0.30),
            new(0.92, 0.88),
            new(0.08, 0.88)
        };

        var h = HomographyMatrix.TryCompute(ground, image);
        Assert.NotNull(h);

        for (int i = 0; i < 4; i++)
        {
            Assert.True(h!.TryTransform(ground[i].X, ground[i].Y, out double u, out double v));
            Assert.Equal(image[i].X, u, precision: 6);
            Assert.Equal(image[i].Y, v, precision: 6);
        }
    }

    [Fact]
    public void HomographyMatrix_DegenerateCollinearPoints_ReturnsNull()
    {
        var collinear = new List<Point2D>
        {
            new(0, 0), new(1, 0), new(2, 0), new(3, 0)
        };
        var dst = new List<Point2D>
        {
            new(0, 0), new(1, 0), new(1, 1), new(0, 1)
        };

        Assert.Null(HomographyMatrix.TryCompute(collinear, dst));
    }

    [Theory]
    [InlineData(0.0, 1.0, 0.0)]
    [InlineData(1.0, 0.0, 90.0)]
    [InlineData(0.0, -1.0, 180.0)]
    [InlineData(-1.0, 0.0, 270.0)]
    public void AngleMath_GroundAzimuthDegrees_MatchesCompassConvention(double gx, double gy, double expectedDeg)
    {
        double actual = AngleMath.GroundAzimuthDegrees(gx, gy);
        Assert.Equal(expectedDeg, actual, precision: 6);
    }
}
