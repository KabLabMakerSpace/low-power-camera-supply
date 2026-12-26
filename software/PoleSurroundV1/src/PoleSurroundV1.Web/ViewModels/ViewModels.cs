using PoleSurroundV1.Core.Configuration;
using PoleSurroundV1.Core.Stitching;
using PoleSurroundV1.Web.Services;

namespace PoleSurroundV1.Web.ViewModels;

public sealed record CompassLabel(string Text, double XPercent, double YPercent, bool IsCamera);

public sealed record CameraTile(string Id, string Name, double YawDeg, bool Enabled);

public sealed class LiveViewModel
{
    public required string Mode { get; init; }
    public required string CaptureMode { get; init; }
    public required double AspectRatio { get; init; }
    public double RangeM { get; init; }
    public required IReadOnlyList<CompassLabel> Labels { get; init; }
    public required IReadOnlyList<CameraTile> Cameras { get; init; }

    public static IReadOnlyList<CompassLabel> BuildLabels(string mode, PoleRigOptions options, IEnumerable<CameraOptions> cameras)
    {
        double heading = options.RigHeadingDeg;
        var marks = new List<(string Text, double Yaw, bool Camera)>
        {
            ("Front", 0, false),
            ("N", -heading, false),
            ("E", 90 - heading, false),
            ("S", 180 - heading, false),
            ("W", 270 - heading, false),
        };
        marks.AddRange(cameras.Select(c => (c.Name, c.YawDeg, true)));

        // Compass letters that land on the same spot as "Front" share one label ("Front · N").
        var merged = new List<(string Text, double Yaw, bool Camera)>();
        foreach (var m in marks)
        {
            int same = merged.FindIndex(x => !x.Camera && !m.Camera && Math.Abs(Mod(x.Yaw - m.Yaw + 180, 360) - 180) < 4);
            if (same >= 0)
                merged[same] = (merged[same].Text + " · " + m.Text, merged[same].Yaw, false);
            else
                merged.Add(m);
        }
        marks = merged;

        var labels = new List<CompassLabel>();
        if (mode == FeedHub.TopDown)
        {
            foreach (var (text, yaw, camera) in marks)
            {
                double screen = (options.TopDown.NorthUp ? yaw + heading : yaw) * Math.PI / 180;
                double r = camera ? 38 : 46;
                labels.Add(new CompassLabel(text, 50 + r * Math.Sin(screen), 50 - r * Math.Cos(screen), camera));
            }
        }
        else
        {
            double center = StitchLutBuilder.PanoramaCenterYaw(options.Panorama, heading);
            foreach (var (text, yaw, camera) in marks)
            {
                double frac = Mod(yaw - center + 180, 360) / 360;
                labels.Add(new CompassLabel(text, frac * 100, 0, camera));
                if (frac < 0.03)
                    labels.Add(new CompassLabel(text, (frac + 1) * 100, 0, camera)); // the seam at the back shows on both ends
            }
        }
        return labels;
    }

    private static double Mod(double a, double m) => ((a % m) + m) % m;
}

public sealed class CameraRow
{
    public required CameraOptions Configured { get; init; }
    public required CameraOptions Effective { get; init; }
    public required CameraStatus Status { get; init; }
    public required string SourceShown { get; init; }
}

public sealed class CamerasViewModel
{
    public required PoleRigOptions Options { get; init; }
    public required IReadOnlyList<CameraRow> Rows { get; init; }
    public required StitchStats Stats { get; init; }
}

/// <summary>Form fields for one camera on the Calibrate page.</summary>
public sealed class CalibrationForm
{
    public string Id { get; set; } = "";
    public double YawDeg { get; set; }
    public double TiltDeg { get; set; }
    public double RollDeg { get; set; }
    public double HfovDeg { get; set; }
    public double K1 { get; set; }
    public double K2 { get; set; }
    public double MountRadiusM { get; set; }
    public double HeightM { get; set; }

    public static CalibrationForm From(CameraOptions c) => new()
    {
        Id = c.Id,
        YawDeg = c.YawDeg,
        TiltDeg = c.TiltDeg,
        RollDeg = c.RollDeg,
        HfovDeg = c.HfovDeg,
        K1 = c.K1,
        K2 = c.K2,
        MountRadiusM = c.MountRadiusM,
        HeightM = c.HeightM,
    };

    public CameraCalibration ToCalibration() => new()
    {
        YawDeg = YawDeg,
        TiltDeg = TiltDeg,
        RollDeg = RollDeg,
        HfovDeg = HfovDeg,
        K1 = K1,
        K2 = K2,
        MountRadiusM = MountRadiusM,
        HeightM = HeightM,
    };
}

public sealed class CalibrateViewModel
{
    public required string Mode { get; init; }
    public required IReadOnlyList<(CameraOptions Camera, CalibrationForm Form)> Cameras { get; init; }
    public required bool HasUnsavedChanges { get; init; }
    public required string CalibrationPath { get; init; }
    public string? Message { get; init; }
    public string? Error { get; init; }
}
