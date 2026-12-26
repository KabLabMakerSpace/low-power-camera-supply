using System.Diagnostics;
using PoleView.Web.Models;

namespace PoleView.Web.Services;

/// <summary>
/// Coordinates the 4 pole-camera stream workers, runs the bird's-eye stitching loop,
/// handles live calibration updates, and broadcasts stitched frames to connected viewers.
/// </summary>
public sealed class StitchingPipelineService : BackgroundService
{
    private readonly CalibrationStore _calibrationStore;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<StitchingPipelineService> _logger;
    private readonly ILoggerFactory _loggerFactory;
    private readonly BirdsEyeStitcher _stitcher;
    private readonly Stopwatch _sharedClock = Stopwatch.StartNew();

    private readonly SemaphoreSlim _workersLock = new(1, 1);
    private List<CameraStreamWorker> _workers = [];

    private readonly object _stateLock = new();
    private volatile CameraFrame? _latestStitchedFrame;
    private TaskCompletionSource<CameraFrame> _nextFrameSignal = CreateFrameSignal();

    private long _stitchedFrameCount;
    private double _stitchedFps;
    private double _lastStitchMs;
    private DateTimeOffset? _lastStitchedUtc;
    private long _fpsWindowFrames;
    private DateTimeOffset _fpsWindowStart = DateTimeOffset.UtcNow;

    public StitchingPipelineService(
        CalibrationStore calibrationStore,
        IHttpClientFactory httpClientFactory,
        ILogger<StitchingPipelineService> logger,
        ILoggerFactory loggerFactory)
    {
        _calibrationStore = calibrationStore;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
        _loggerFactory = loggerFactory;
        _stitcher = new BirdsEyeStitcher(_calibrationStore.GetCurrent());

        _calibrationStore.ConfigurationChanged += OnConfigurationChanged;
    }

    public CameraFrame? LatestStitchedFrame => _latestStitchedFrame;

    public CameraFrame? GetCameraFrame(string idOrIndex)
    {
        var workers = _workers;
        if (int.TryParse(idOrIndex, out int idx) && idx >= 0 && idx < workers.Count)
        {
            return workers[idx].LatestFrame;
        }

        foreach (var worker in workers)
        {
            if (string.Equals(worker.CameraId, idOrIndex, StringComparison.OrdinalIgnoreCase))
            {
                return worker.LatestFrame;
            }
        }

        return null;
    }

    public Task<CameraFrame> WaitForNextStitchedFrameAsync(CancellationToken ct)
    {
        Task<CameraFrame> task;
        lock (_stateLock)
        {
            task = _nextFrameSignal.Task;
        }

        return task.WaitAsync(ct);
    }

    public StitcherStatus GetStatus()
    {
        var config = _calibrationStore.GetCurrent();
        var workers = _workers;
        var camStatuses = workers.Select(w => w.GetStatus()).ToList();
        int activeCount = camStatuses.Count(c => c.Enabled && c.State == "Connected");

        lock (_stateLock)
        {
            return new StitcherStatus
            {
                Fps = Math.Round(_stitchedFps, 1),
                FrameCount = _stitchedFrameCount,
                LastStitchMs = Math.Round(_lastStitchMs, 2),
                LutBuildMs = Math.Round(_stitcher.LastLutBuildMs, 1),
                OutputWidth = config.OutputWidth,
                OutputHeight = config.OutputHeight,
                CoverageRadiusMeters = config.CoverageRadiusMeters,
                ActiveCameraCount = activeCount,
                LastFrameUtc = _lastStitchedUtc,
                Cameras = camStatuses
            };
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await SyncWorkersAsync(_calibrationStore.GetCurrent());

        _logger.LogInformation("PoleView stitching pipeline started with {CameraCount} cameras.", _workers.Count);

        while (!stoppingToken.IsCancellationRequested)
        {
            var config = _calibrationStore.GetCurrent();
            int delayMs = Math.Max(20, (int)Math.Round(1000.0 / Math.Max(1, config.TargetFps)));
            var frameStart = Stopwatch.GetTimestamp();

            try
            {
                var currentWorkers = _workers;
                var frames = new CameraFrame?[currentWorkers.Count];
                for (int i = 0; i < currentWorkers.Count; i++)
                {
                    frames[i] = currentWorkers[i].LatestFrame;
                }

                var stitched = _stitcher.Stitch(frames, out double stitchMs);
                PublishStitchedFrame(stitched, stitchMs);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogError(ex, "Error stitching bird's-eye frame");
            }

            double elapsedMs = Stopwatch.GetElapsedTime(frameStart).TotalMilliseconds;
            int remainingMs = (int)Math.Max(5, delayMs - elapsedMs);

            try
            {
                await Task.Delay(remainingMs, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private void OnConfigurationChanged(BirdsEyeConfig updatedConfig)
    {
        _stitcher.UpdateConfiguration(updatedConfig);
        _ = Task.Run(async () =>
        {
            try
            {
                await SyncWorkersAsync(updatedConfig);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to sync camera workers after configuration update");
            }
        });
    }

    private async Task SyncWorkersAsync(BirdsEyeConfig config)
    {
        await _workersLock.WaitAsync();
        try
        {
            var oldWorkers = _workers;
            var newWorkers = new List<CameraStreamWorker>(config.Cameras.Count);
            var toDispose = new List<CameraStreamWorker>();

            for (int i = 0; i < config.Cameras.Count; i++)
            {
                var camConfig = config.Cameras[i];
                var existing = oldWorkers.FirstOrDefault(w =>
                    string.Equals(w.CameraId, camConfig.Id, StringComparison.OrdinalIgnoreCase));

                if (existing is not null && !existing.RequiresRestartFor(camConfig, config))
                {
                    existing.UpdateMetadata(camConfig, config);
                    newWorkers.Add(existing);
                }
                else
                {
                    if (existing is not null)
                    {
                        toDispose.Add(existing);
                    }

                    var worker = new CameraStreamWorker(
                        camConfig,
                        config,
                        _httpClientFactory,
                        _sharedClock,
                        _loggerFactory.CreateLogger<CameraStreamWorker>());
                    worker.Start();
                    newWorkers.Add(worker);
                }
            }

            foreach (var old in oldWorkers)
            {
                if (!newWorkers.Contains(old) && !toDispose.Contains(old))
                {
                    toDispose.Add(old);
                }
            }

            _workers = newWorkers;

            foreach (var worker in toDispose)
            {
                await worker.DisposeAsync();
            }
        }
        finally
        {
            _workersLock.Release();
        }
    }

    private void PublishStitchedFrame(CameraFrame frame, double stitchMs)
    {
        _latestStitchedFrame = frame;
        var now = DateTimeOffset.UtcNow;

        TaskCompletionSource<CameraFrame> previousSignal;
        lock (_stateLock)
        {
            _stitchedFrameCount++;
            _lastStitchMs = stitchMs;
            _lastStitchedUtc = now;
            _fpsWindowFrames++;

            double elapsed = (now - _fpsWindowStart).TotalSeconds;
            if (elapsed >= 1.0)
            {
                _stitchedFps = _fpsWindowFrames / elapsed;
                _fpsWindowFrames = 0;
                _fpsWindowStart = now;
            }

            previousSignal = _nextFrameSignal;
            _nextFrameSignal = CreateFrameSignal();
        }

        previousSignal.TrySetResult(frame);
    }

    private static TaskCompletionSource<CameraFrame> CreateFrameSignal()
        => new(TaskCreationOptions.RunContinuationsAsynchronously);

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _calibrationStore.ConfigurationChanged -= OnConfigurationChanged;
        await base.StopAsync(cancellationToken);

        await _workersLock.WaitAsync(cancellationToken);
        try
        {
            foreach (var worker in _workers)
            {
                await worker.DisposeAsync();
            }
            _workers = [];
        }
        finally
        {
            _workersLock.Release();
        }
    }
}
