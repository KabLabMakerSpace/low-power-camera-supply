using System.Text.Json.Serialization;

namespace PoleView.Web.Models;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CameraSourceType
{
    Auto,
    Simulated,
    Ffmpeg,
    Mjpeg,
    Snapshot
}

public sealed class Point2D
{
    public double X { get; set; }
    public double Y { get; set; }

    public Point2D() { }

    public Point2D(double x, double y)
    {
        X = x;
        Y = y;
    }
}

public sealed class HomographyOverride
{
    public bool Enabled { get; set; }

    /// <summary>
    /// Four image points in normalized [0..1] coordinates (x = u/width, y = v/height).
    /// </summary>
    public List<Point2D> SourceNormalized { get; set; } =
    [
        new(0.20, 0.35),
        new(0.80, 0.35),
        new(0.90, 0.90),
        new(0.10, 0.90)
    ];

    /// <summary>
    /// Corresponding four ground-plane points in meters relative to the pole center (+X = East, +Y = North).
    /// </summary>
    public List<Point2D> GroundMeters { get; set; } =
    [
        new(-3.0, 6.0),
        new(3.0, 6.0),
        new(1.5, 1.5),
        new(-1.5, 1.5)
    ];

    public HomographyOverride Clone() => new()
    {
        Enabled = Enabled,
        SourceNormalized = SourceNormalized.Select(p => new Point2D(p.X, p.Y)).ToList(),
        GroundMeters = GroundMeters.Select(p => new Point2D(p.X, p.Y)).ToList()
    };
}

public sealed class CameraConfig
{
    public string Id { get; set; } = "north";
    public string Name { get; set; } = "North (0°)";
    public bool Enabled { get; set; } = true;
    public string StreamUrl { get; set; } = "sim://north";
    public CameraSourceType SourceType { get; set; } = CameraSourceType.Auto;

    /// <summary>Compass azimuth in degrees: 0 = North (+Y), 90 = East (+X), 180 = South (-Y), 270 = West (-X).</summary>
    public double AzimuthDegrees { get; set; }

    /// <summary>Camera lens height above the ground plane in meters.</summary>
    public double MountHeightMeters { get; set; } = 2.4;

    /// <summary>Radial distance from the pole centerline to the camera lens in meters.</summary>
    public double RadialOffsetMeters { get; set; } = 0.08;

    /// <summary>Downward pitch angle below the horizon in degrees.</summary>
    public double TiltDownDegrees { get; set; } = 38.0;

    /// <summary>Camera roll trim around its optical axis in degrees.</summary>
    public double RollDegrees { get; set; }

    /// <summary>Horizontal field of view in degrees (Wyze Cam v3 is ~110° HFOV).</summary>
    public double HorizontalFovDegrees { get; set; } = 110.0;

    /// <summary>Brown-Conrady radial distortion k1 coefficient (0 = rectilinear, negative = barrel distortion).</summary>
    public double RadialDistortionK1 { get; set; }

    /// <summary>Per-camera brightness multiplier (0.4 to 2.0) to balance exposure across directions.</summary>
    public double ExposureGain { get; set; } = 1.0;

    public HomographyOverride? ManualHomography { get; set; }

    public CameraConfig Clone() => new()
    {
        Id = Id,
        Name = Name,
        Enabled = Enabled,
        StreamUrl = StreamUrl,
        SourceType = SourceType,
        AzimuthDegrees = AzimuthDegrees,
        MountHeightMeters = MountHeightMeters,
        RadialOffsetMeters = RadialOffsetMeters,
        TiltDownDegrees = TiltDownDegrees,
        RollDegrees = RollDegrees,
        HorizontalFovDegrees = HorizontalFovDegrees,
        RadialDistortionK1 = RadialDistortionK1,
        ExposureGain = ExposureGain,
        ManualHomography = ManualHomography?.Clone()
    };
}
