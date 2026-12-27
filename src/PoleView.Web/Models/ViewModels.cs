namespace PoleView.Web.Models;

public sealed class CameraRuntimeStatus
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public bool Enabled { get; init; }
    public string StreamUrl { get; init; } = string.Empty;
    public string ResolvedSourceType { get; init; } = string.Empty;
    public string State { get; init; } = "Starting";
    public double Fps { get; init; }
    public long FrameCount { get; init; }
    public int FrameWidth { get; init; }
    public int FrameHeight { get; init; }
    public DateTimeOffset? LastFrameUtc { get; init; }
    public string? LastError { get; init; }
    public double AzimuthDegrees { get; init; }
}

public sealed class StitcherStatus
{
    public double Fps { get; init; }
    public long FrameCount { get; init; }
    public double LastStitchMs { get; init; }
    public double LutBuildMs { get; init; }
    public int OutputWidth { get; init; }
    public int OutputHeight { get; init; }
    public double CoverageRadiusMeters { get; init; }
    public int ActiveCameraCount { get; init; }
    public DateTimeOffset? LastFrameUtc { get; init; }
    public IReadOnlyList<CameraRuntimeStatus> Cameras { get; init; } = [];
}

public sealed class DashboardViewModel
{
    public BirdsEyeConfig Config { get; init; } = BirdsEyeConfig.CreateDefault();
    public StitcherStatus Status { get; init; } = new();
}

public sealed class CalibrationViewModel
{
    public BirdsEyeConfig Config { get; init; } = BirdsEyeConfig.CreateDefault();
}
