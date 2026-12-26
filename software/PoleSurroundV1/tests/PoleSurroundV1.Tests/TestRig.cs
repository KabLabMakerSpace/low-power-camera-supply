using PoleSurroundV1.Core.Configuration;
using PoleSurroundV1.Core.Geometry;

namespace PoleSurroundV1.Tests;

/// <summary>The default four-camera rig from appsettings.json, built in code for tests.</summary>
internal static class TestRig
{
    public const int Width = 320;
    public const int Height = 180;

    public static PoleRigOptions Options(CaptureMode mode = CaptureMode.Simulated)
    {
        var o = new PoleRigOptions
        {
            Mode = mode,
            CaptureWidth = Width,
            CaptureHeight = Height,
            Panorama = new PanoramaOptions { Width = 720, Height = 120, MinElevationDeg = -42, MaxElevationDeg = 18, SceneDistanceM = 8 },
            TopDown = new TopDownOptions { SizePx = 240, RangeM = 6 },
            Simulation = new SimulationOptions { WallDistanceM = 8, ShowMovingMarker = false },
        };
        o.Cameras.AddRange(Cameras());
        return o;
    }

    public static List<CameraOptions> Cameras() =>
    [
        Camera("front", 0, 0.10),
        Camera("right", 90, 0.097),
        Camera("back", 180, 0.10),
        Camera("left", 270, 0.097),
    ];

    public static CameraOptions Camera(string id, double yaw, double radius = 0.1) => new()
    {
        Id = id,
        Name = id,
        Source = $"rtsp://localhost:8554/pole-{id}",
        YawDeg = yaw,
        TiltDeg = -15,
        HfovDeg = 114,
        Lens = LensModel.Equidistant,
        MountRadiusM = radius,
        HeightM = 1.5,
    };

    public static List<CameraModel> Models(IEnumerable<CameraOptions> cameras) =>
        cameras.Select(c => new CameraModel(c, Width, Height)).ToList();
}
