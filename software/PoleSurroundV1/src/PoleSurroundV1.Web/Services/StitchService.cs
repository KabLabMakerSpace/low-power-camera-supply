using System.Diagnostics;
using PoleSurroundV1.Core.Imaging;
using PoleSurroundV1.Core.Stitching;

namespace PoleSurroundV1.Web.Services;

/// <summary>
/// Builds the stitched feeds. Each stitched view is only rendered while someone has asked for it in the
/// last <see cref="DemandWindow"/>, so an unwatched app idles. Lookup tables are rebuilt when calibration changes.
/// </summary>
public sealed class StitchService : BackgroundService
{
    public static readonly TimeSpan DemandWindow = TimeSpan.FromSeconds(15);

    private readonly RigState _rig;
    private readonly FeedHub _hub;
    private readonly StitchStats _stats;
    private readonly ILogger<StitchService> _logger;
    private readonly Dictionary<string, (int Version, StitchLut Lut)> _luts = new();

    public StitchService(RigState rig, FeedHub hub, StitchStats stats, ILogger<StitchService> logger)
    {
        _rig = rig;
        _hub = hub;
        _stats = stats;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1.0 / _rig.Options.OutputFps));
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                foreach (var mode in FeedHub.StitchedModes)
                {
                    var feed = _hub.Stitched(mode)!;
                    if (!feed.WantedWithin(DemandWindow))
                        continue;
                    try
                    {
                        RenderOnce(mode, feed);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Stitching {Mode} failed", mode);
                    }
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }

    /// <summary>Returns the lookup table for a mode, building it if calibration changed.</summary>
    public StitchLut GetLut(string mode)
    {
        var snapshot = _rig.Current;
        lock (_luts)
        {
            if (_luts.TryGetValue(mode, out var cached) && cached.Version == snapshot.Version)
                return cached.Lut;
        }

        var options = _rig.Options;
        var sw = Stopwatch.StartNew();
        var lut = mode == FeedHub.TopDown
            ? StitchLutBuilder.BuildTopDown(snapshot.Models, options.TopDown, options.RigHeadingDeg, options.FeatherFraction)
            : StitchLutBuilder.BuildPanorama(snapshot.Models, options.Panorama, options.RigHeadingDeg, options.FeatherFraction);
        sw.Stop();

        _stats.LastLutBuildMs = Math.Round(sw.Elapsed.TotalMilliseconds, 1);
        _stats.LutVersion = snapshot.Version;
        _stats.CoveragePercent[mode] = Math.Round(lut.Coverage() * 100, 1);
        _stats.OverlapPercent[mode] = Math.Round(lut.OverlapShare() * 100, 1);
        _logger.LogInformation("Built {Mode} lookup table v{Version} in {Ms} ms ({Coverage}% covered)",
            mode, snapshot.Version, _stats.LastLutBuildMs, _stats.CoveragePercent[mode]);

        lock (_luts)
            _luts[mode] = (snapshot.Version, lut);
        return lut;
    }

    private void RenderOnce(string mode, FrameFeed feed)
    {
        var snapshot = _rig.Current;
        var frames = snapshot.Cameras.Select(c => _hub.Camera(c.Id)?.Latest).ToList();
        if (frames.All(f => f is null))
            return;

        var lut = GetLut(mode);
        if (lut.CameraCount != frames.Count)
            return;

        var sw = Stopwatch.StartNew();
        var output = new RgbFrame(lut.Width, lut.Height) { Timestamp = DateTimeOffset.UtcNow };
        Stitcher.Render(lut, frames, output);
        _stats.LastRenderMs = Math.Round(sw.Elapsed.TotalMilliseconds, 1);
        feed.Publish(output);
    }
}
