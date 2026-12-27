using System.Collections.Concurrent;

namespace PoleSurroundV1.Web.Services;

/// <summary>Live health of one camera feed, shown on the pages and at /api/status.</summary>
public sealed class CameraStatus
{
    private readonly object _gate = new();
    private DateTimeOffset _lastFrameAt;
    private double _fps;

    public required string Id { get; init; }
    public string State { get; set; } = "starting";
    public string? LastError { get; set; }
    public string? Source { get; set; }
    public long FramesReceived { get; private set; }

    public DateTimeOffset? LastFrameAt
    {
        get { lock (_gate) return FramesReceived == 0 ? null : _lastFrameAt; }
    }

    public double Fps
    {
        get { lock (_gate) return Math.Round(_fps, 1); }
    }

    public void OnFrame()
    {
        lock (_gate)
        {
            var now = DateTimeOffset.UtcNow;
            if (FramesReceived > 0)
            {
                double dt = (now - _lastFrameAt).TotalSeconds;
                if (dt > 0)
                    _fps = _fps == 0 ? 1 / dt : _fps * 0.9 + 0.1 / dt;
            }
            _lastFrameAt = now;
            FramesReceived++;
            State = "streaming";
        }
    }
}

public sealed class CameraStatusBoard
{
    private readonly ConcurrentDictionary<string, CameraStatus> _statuses = new(StringComparer.OrdinalIgnoreCase);

    public CameraStatus For(string id) => _statuses.GetOrAdd(id, key => new CameraStatus { Id = key });

    public IReadOnlyCollection<CameraStatus> All => _statuses.Values.ToList();
}

/// <summary>Timing and coverage of the stitched views.</summary>
public sealed class StitchStats
{
    public double LastRenderMs { get; set; }
    public double LastLutBuildMs { get; set; }
    public int LutVersion { get; set; }
    public ConcurrentDictionary<string, double> CoveragePercent { get; } = new();
    public ConcurrentDictionary<string, double> OverlapPercent { get; } = new();
}
