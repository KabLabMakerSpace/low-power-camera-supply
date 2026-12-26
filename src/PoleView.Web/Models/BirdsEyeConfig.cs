namespace PoleView.Web.Models;

public sealed class BirdsEyeConfig
{
    public const string SectionName = "PoleView";

    public int OutputWidth { get; set; } = 720;
    public int OutputHeight { get; set; } = 720;

    /// <summary>Half-width of the stitched ground plane in meters (10 m = 20 m x 20 m coverage).</summary>
    public double CoverageRadiusMeters { get; set; } = 10.0;

    /// <summary>Inner blind-spot radius directly beneath the pole collar in meters.</summary>
    public double PoleBlindSpotRadiusMeters { get; set; } = 0.55;

    public int TargetFps { get; set; } = 15;
    public int JpegQuality { get; set; } = 82;

    /// <summary>Target decode dimensions for simulated or ffmpeg-ingested camera frames.</summary>
    public int CaptureWidth { get; set; } = 640;
    public int CaptureHeight { get; set; } = 360;

    /// <summary>Angular width in degrees over which adjacent camera sectors smoothly blend.</summary>
    public double BlendFeatherDegrees { get; set; } = 16.0;

    /// <summary>Fraction of source frame width/height faded near image borders.</summary>
    public double EdgeMarginFraction { get; set; } = 0.05;

    public bool ShowCompassOverlay { get; set; } = true;
    public bool ShowRangeRings { get; set; } = true;
    public double RangeRingSpacingMeters { get; set; } = 2.5;
    public bool ShowSeamGuides { get; set; } = false;

    public string FfmpegPath { get; set; } = "ffmpeg";

    public List<CameraConfig> Cameras { get; set; } = [];

    public static BirdsEyeConfig CreateDefault() => new()
    {
        OutputWidth = 720,
        OutputHeight = 720,
        CoverageRadiusMeters = 10.0,
        PoleBlindSpotRadiusMeters = 0.55,
        TargetFps = 15,
        JpegQuality = 82,
        CaptureWidth = 640,
        CaptureHeight = 360,
        BlendFeatherDegrees = 16.0,
        EdgeMarginFraction = 0.05,
        ShowCompassOverlay = true,
        ShowRangeRings = true,
        RangeRingSpacingMeters = 2.5,
        ShowSeamGuides = false,
        FfmpegPath = "ffmpeg",
        Cameras =
        [
            new CameraConfig
            {
                Id = "north",
                Name = "North (0°)",
                StreamUrl = "sim://north",
                AzimuthDegrees = 0
            },
            new CameraConfig
            {
                Id = "east",
                Name = "East (90°)",
                StreamUrl = "sim://east",
                AzimuthDegrees = 90
            },
            new CameraConfig
            {
                Id = "south",
                Name = "South (180°)",
                StreamUrl = "sim://south",
                AzimuthDegrees = 180
            },
            new CameraConfig
            {
                Id = "west",
                Name = "West (270°)",
                StreamUrl = "sim://west",
                AzimuthDegrees = 270
            }
        ]
    };

    public BirdsEyeConfig Clone() => new()
    {
        OutputWidth = OutputWidth,
        OutputHeight = OutputHeight,
        CoverageRadiusMeters = CoverageRadiusMeters,
        PoleBlindSpotRadiusMeters = PoleBlindSpotRadiusMeters,
        TargetFps = TargetFps,
        JpegQuality = JpegQuality,
        CaptureWidth = CaptureWidth,
        CaptureHeight = CaptureHeight,
        BlendFeatherDegrees = BlendFeatherDegrees,
        EdgeMarginFraction = EdgeMarginFraction,
        ShowCompassOverlay = ShowCompassOverlay,
        ShowRangeRings = ShowRangeRings,
        RangeRingSpacingMeters = RangeRingSpacingMeters,
        ShowSeamGuides = ShowSeamGuides,
        FfmpegPath = FfmpegPath,
        Cameras = Cameras.Select(c => c.Clone()).ToList()
    };

    public void Normalize()
    {
        OutputWidth = Math.Clamp(OutputWidth, 240, 1920);
        OutputHeight = Math.Clamp(OutputHeight, 240, 1920);
        CoverageRadiusMeters = Math.Clamp(CoverageRadiusMeters, 2.0, 50.0);
        PoleBlindSpotRadiusMeters = Math.Clamp(PoleBlindSpotRadiusMeters, 0.0, CoverageRadiusMeters * 0.4);
        TargetFps = Math.Clamp(TargetFps, 1, 30);
        JpegQuality = Math.Clamp(JpegQuality, 35, 98);
        CaptureWidth = Math.Clamp(CaptureWidth, 160, 1920);
        CaptureHeight = Math.Clamp(CaptureHeight, 120, 1080);
        BlendFeatherDegrees = Math.Clamp(BlendFeatherDegrees, 2.0, 45.0);
        EdgeMarginFraction = Math.Clamp(EdgeMarginFraction, 0.0, 0.25);
        RangeRingSpacingMeters = Math.Clamp(RangeRingSpacingMeters, 0.5, 20.0);
        FfmpegPath = string.IsNullOrWhiteSpace(FfmpegPath) ? "ffmpeg" : FfmpegPath.Trim();

        if (Cameras.Count == 0)
        {
            Cameras = CreateDefault().Cameras;
        }

        for (int i = 0; i < Cameras.Count; i++)
        {
            var cam = Cameras[i];
            cam.Id = string.IsNullOrWhiteSpace(cam.Id) ? $"cam{i + 1}" : cam.Id.Trim().ToLowerInvariant();
            cam.Name = string.IsNullOrWhiteSpace(cam.Name) ? $"Camera {i + 1}" : cam.Name.Trim();
            cam.StreamUrl = cam.StreamUrl?.Trim() ?? string.Empty;
            cam.AzimuthDegrees = ((cam.AzimuthDegrees % 360.0) + 360.0) % 360.0;
            cam.MountHeightMeters = Math.Clamp(cam.MountHeightMeters, 0.3, 30.0);
            cam.RadialOffsetMeters = Math.Clamp(cam.RadialOffsetMeters, 0.0, 2.0);
            cam.TiltDownDegrees = Math.Clamp(cam.TiltDownDegrees, 5.0, 85.0);
            cam.RollDegrees = Math.Clamp(cam.RollDegrees, -45.0, 45.0);
            cam.HorizontalFovDegrees = Math.Clamp(cam.HorizontalFovDegrees, 40.0, 160.0);
            cam.RadialDistortionK1 = Math.Clamp(cam.RadialDistortionK1, -0.5, 0.5);
            cam.ExposureGain = Math.Clamp(cam.ExposureGain, 0.4, 2.0);
        }
    }
}
