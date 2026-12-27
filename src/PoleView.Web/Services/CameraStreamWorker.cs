using System.Diagnostics;
using PoleView.Web.Models;

namespace PoleView.Web.Services;

/// <summary>
/// Reads video frames asynchronously from a single pole-mounted camera source
/// (Simulated 3D feed, HTTP MJPEG, HTTP JPEG snapshot, or RTSP/HLS/file via FFmpeg)
/// with automatic reconnection and live telemetry tracking.
/// </summary>
public sealed class CameraStreamWorker : IAsyncDisposable
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger _logger;
    private readonly Stopwatch _sharedClock;
    private readonly object _statusLock = new();

    private CancellationTokenSource? _cts;
    private Task? _runTask;

    private CameraConfig _camera;
    private int _captureWidth;
    private int _captureHeight;
    private int _targetFps;
    private int _jpegQuality;
    private string _ffmpegPath;

    private volatile CameraFrame? _latestFrame;
    private long _frameCount;
    private double _fps;
    private DateTimeOffset? _lastFrameUtc;
    private string _state = "Starting";
    private string? _lastError;
    private string _resolvedSourceType = "Auto";

    private long _fpsWindowFrames;
    private DateTimeOffset _fpsWindowStart = DateTimeOffset.UtcNow;

    public string CameraId => _camera.Id;
    public CameraFrame? LatestFrame => _latestFrame;

    public CameraStreamWorker(
        CameraConfig camera,
        BirdsEyeConfig globalConfig,
        IHttpClientFactory httpClientFactory,
        Stopwatch sharedClock,
        ILogger logger)
    {
        _camera = camera.Clone();
        _captureWidth = globalConfig.CaptureWidth;
        _captureHeight = globalConfig.CaptureHeight;
        _targetFps = globalConfig.TargetFps;
        _jpegQuality = globalConfig.JpegQuality;
        _ffmpegPath = globalConfig.FfmpegPath;
        _httpClientFactory = httpClientFactory;
        _sharedClock = sharedClock;
        _logger = logger;
        _resolvedSourceType = ResolveSourceType(_camera).ToString();
    }

    public static CameraSourceType ResolveSourceType(CameraConfig camera)
    {
        if (camera.SourceType != CameraSourceType.Auto)
        {
            return camera.SourceType;
        }

        string url = camera.StreamUrl?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(url) || url.StartsWith("sim://", StringComparison.OrdinalIgnoreCase))
        {
            return CameraSourceType.Simulated;
        }

        if (url.StartsWith("rtsp://", StringComparison.OrdinalIgnoreCase) ||
            url.StartsWith("rtsps://", StringComparison.OrdinalIgnoreCase) ||
            url.StartsWith("rtmp://", StringComparison.OrdinalIgnoreCase) ||
            url.StartsWith("udp://", StringComparison.OrdinalIgnoreCase) ||
            url.EndsWith(".m3u8", StringComparison.OrdinalIgnoreCase) ||
            url.EndsWith(".mp4", StringComparison.OrdinalIgnoreCase) ||
            url.EndsWith(".mkv", StringComparison.OrdinalIgnoreCase) ||
            url.EndsWith(".avi", StringComparison.OrdinalIgnoreCase) ||
            url.StartsWith("/dev/video", StringComparison.OrdinalIgnoreCase))
        {
            return CameraSourceType.Ffmpeg;
        }

        if (url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            if (url.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ||
                url.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase) ||
                url.Contains("snapshot", StringComparison.OrdinalIgnoreCase))
            {
                return CameraSourceType.Snapshot;
            }

            return CameraSourceType.Mjpeg;
        }

        return CameraSourceType.Ffmpeg;
    }

    public void Start()
    {
        _cts = new CancellationTokenSource();
        _runTask = Task.Run(() => RunLoopAsync(_cts.Token), _cts.Token);
    }

    public bool RequiresRestartFor(CameraConfig nextCamera, BirdsEyeConfig nextGlobal)
    {
        if (_camera.Enabled != nextCamera.Enabled ||
            !string.Equals(_camera.StreamUrl, nextCamera.StreamUrl, StringComparison.Ordinal) ||
            _camera.SourceType != nextCamera.SourceType ||
            _captureWidth != nextGlobal.CaptureWidth ||
            _captureHeight != nextGlobal.CaptureHeight ||
            _targetFps != nextGlobal.TargetFps ||
            !string.Equals(_ffmpegPath, nextGlobal.FfmpegPath, StringComparison.Ordinal))
        {
            return true;
        }

        // For simulated cameras, restart renderer if the camera pose changed so perspective stays faithful.
        if (ResolveSourceType(nextCamera) == CameraSourceType.Simulated)
        {
            return Math.Abs(_camera.AzimuthDegrees - nextCamera.AzimuthDegrees) > 1e-4 ||
                   Math.Abs(_camera.TiltDownDegrees - nextCamera.TiltDownDegrees) > 1e-4 ||
                   Math.Abs(_camera.RollDegrees - nextCamera.RollDegrees) > 1e-4 ||
                   Math.Abs(_camera.MountHeightMeters - nextCamera.MountHeightMeters) > 1e-4 ||
                   Math.Abs(_camera.RadialOffsetMeters - nextCamera.RadialOffsetMeters) > 1e-4 ||
                   Math.Abs(_camera.HorizontalFovDegrees - nextCamera.HorizontalFovDegrees) > 1e-4 ||
                   Math.Abs(_camera.RadialDistortionK1 - nextCamera.RadialDistortionK1) > 1e-4 ||
                   !string.Equals(_camera.Name, nextCamera.Name, StringComparison.Ordinal);
        }

        return false;
    }

    public void UpdateMetadata(CameraConfig nextCamera, BirdsEyeConfig nextGlobal)
    {
        lock (_statusLock)
        {
            _camera = nextCamera.Clone();
            _jpegQuality = nextGlobal.JpegQuality;
        }
    }

    public CameraRuntimeStatus GetStatus()
    {
        lock (_statusLock)
        {
            var frame = _latestFrame;
            return new CameraRuntimeStatus
            {
                Id = _camera.Id,
                Name = _camera.Name,
                Enabled = _camera.Enabled,
                StreamUrl = _camera.StreamUrl,
                ResolvedSourceType = _resolvedSourceType,
                State = _state,
                Fps = Math.Round(_fps, 1),
                FrameCount = _frameCount,
                FrameWidth = frame?.Width ?? 0,
                FrameHeight = frame?.Height ?? 0,
                LastFrameUtc = _lastFrameUtc,
                LastError = _lastError,
                AzimuthDegrees = _camera.AzimuthDegrees
            };
        }
    }

    private async Task RunLoopAsync(CancellationToken ct)
    {
        if (!_camera.Enabled)
        {
            SetState("Disabled", null);
            _latestFrame = null;
            return;
        }

        var sourceType = ResolveSourceType(_camera);
        lock (_statusLock)
        {
            _resolvedSourceType = sourceType.ToString();
        }

        int backoffMs = 1000;

        while (!ct.IsCancellationRequested)
        {
            try
            {
                SetState("Connecting", null);
                switch (sourceType)
                {
                    case CameraSourceType.Simulated:
                        await RunSimulatedLoopAsync(ct);
                        break;
                    case CameraSourceType.Mjpeg:
                        await RunMjpegLoopAsync(ct);
                        break;
                    case CameraSourceType.Snapshot:
                        await RunSnapshotLoopAsync(ct);
                        break;
                    case CameraSourceType.Ffmpeg:
                        await RunFfmpegLoopAsync(ct);
                        break;
                }

                backoffMs = 1000;
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Camera {CameraId} ({Url}) stream error; reconnecting in {BackoffMs}ms",
                    _camera.Id, _camera.StreamUrl, backoffMs);
                SetState("Reconnecting", ex.Message);

                try
                {
                    await Task.Delay(backoffMs, ct);
                }
                catch (OperationCanceledException)
                {
                    break;
                }

                backoffMs = Math.Min(backoffMs * 2, 15000);
            }
        }
    }

    private async Task RunSimulatedLoopAsync(CancellationToken ct)
    {
        var renderer = new SimulatedCameraRenderer(_camera, _captureWidth, _captureHeight);
        var interval = TimeSpan.FromMilliseconds(1000.0 / Math.Max(1, _targetFps));
        using var timer = new PeriodicTimer(interval);

        // Produce an immediate initial frame so dashboards and snapshots respond right away.
        PublishFrame(renderer.RenderFrame(_sharedClock.Elapsed.TotalSeconds, _jpegQuality));
        SetState("Connected", null);

        while (await timer.WaitForNextTickAsync(ct))
        {
            var frame = renderer.RenderFrame(_sharedClock.Elapsed.TotalSeconds, _jpegQuality);
            PublishFrame(frame);
        }
    }

    private async Task RunMjpegLoopAsync(CancellationToken ct)
    {
        var client = _httpClientFactory.CreateClient("CameraStreams");
        using var request = new HttpRequestMessage(HttpMethod.Get, _camera.StreamUrl);
        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        SetState("Connected", null);

        await foreach (byte[] jpeg in MjpegFrameReader.ReadFramesAsync(stream, cancellationToken: ct))
        {
            try
            {
                var frame = CameraFrame.FromJpegBytes(jpeg);
                PublishFrame(frame);
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "Skipped corrupt MJPEG frame on camera {CameraId}", _camera.Id);
            }
        }
    }

    private async Task RunSnapshotLoopAsync(CancellationToken ct)
    {
        var client = _httpClientFactory.CreateClient("CameraStreams");
        var interval = TimeSpan.FromMilliseconds(1000.0 / Math.Max(1, _targetFps));
        using var timer = new PeriodicTimer(interval);

        while (await timer.WaitForNextTickAsync(ct))
        {
            byte[] jpeg = await client.GetByteArrayAsync(_camera.StreamUrl, ct);
            var frame = CameraFrame.FromJpegBytes(jpeg);
            SetState("Connected", null);
            PublishFrame(frame);
        }
    }

    private async Task RunFfmpegLoopAsync(CancellationToken ct)
    {
        var psi = new ProcessStartInfo
        {
            FileName = _ffmpegPath,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        psi.ArgumentList.Add("-hide_banner");
        psi.ArgumentList.Add("-loglevel");
        psi.ArgumentList.Add("error");
        psi.ArgumentList.Add("-nostdin");

        if (_camera.StreamUrl.StartsWith("rtsp://", StringComparison.OrdinalIgnoreCase) ||
            _camera.StreamUrl.StartsWith("rtsps://", StringComparison.OrdinalIgnoreCase))
        {
            psi.ArgumentList.Add("-rtsp_transport");
            psi.ArgumentList.Add("tcp");
            psi.ArgumentList.Add("-fflags");
            psi.ArgumentList.Add("nobuffer");
            psi.ArgumentList.Add("-flags");
            psi.ArgumentList.Add("low_delay");
        }
        else if (File.Exists(_camera.StreamUrl))
        {
            // Loop local test video files continuously.
            psi.ArgumentList.Add("-stream_loop");
            psi.ArgumentList.Add("-1");
            psi.ArgumentList.Add("-re");
        }

        psi.ArgumentList.Add("-i");
        psi.ArgumentList.Add(_camera.StreamUrl);
        psi.ArgumentList.Add("-an");
        psi.ArgumentList.Add("-vf");
        psi.ArgumentList.Add($"fps={_targetFps},scale={_captureWidth}:{_captureHeight}");
        psi.ArgumentList.Add("-q:v");
        psi.ArgumentList.Add("5");
        psi.ArgumentList.Add("-f");
        psi.ArgumentList.Add("image2pipe");
        psi.ArgumentList.Add("-vcodec");
        psi.ArgumentList.Add("mjpeg");
        psi.ArgumentList.Add("pipe:1");

        using var process = Process.Start(psi)
            ?? throw new InvalidOperationException($"Failed to launch FFmpeg executable '{_ffmpegPath}'.");

        using var registration = ct.Register(() =>
        {
            try
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                }
            }
            catch
            {
                // Ignore race when process already exited.
            }
        });

        var stderrTask = process.StandardError.ReadToEndAsync(ct);

        await foreach (byte[] jpeg in MjpegFrameReader.ReadFramesAsync(process.StandardOutput.BaseStream, cancellationToken: ct))
        {
            try
            {
                var frame = CameraFrame.FromJpegBytes(jpeg);
                SetState("Connected", null);
                PublishFrame(frame);
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "Skipped malformed FFmpeg frame on camera {CameraId}", _camera.Id);
            }
        }

        if (!ct.IsCancellationRequested)
        {
            await process.WaitForExitAsync(ct);
            string stderr = (await stderrTask).Trim();
            throw new IOException(string.IsNullOrEmpty(stderr)
                ? $"FFmpeg exited with code {process.ExitCode}."
                : $"FFmpeg error ({process.ExitCode}): {stderr}");
        }
    }

    private void PublishFrame(CameraFrame frame)
    {
        _latestFrame = frame;
        var now = DateTimeOffset.UtcNow;

        lock (_statusLock)
        {
            _frameCount++;
            _lastFrameUtc = now;
            _fpsWindowFrames++;

            double elapsed = (now - _fpsWindowStart).TotalSeconds;
            if (elapsed >= 1.0)
            {
                _fps = _fpsWindowFrames / elapsed;
                _fpsWindowFrames = 0;
                _fpsWindowStart = now;
            }
        }
    }

    private void SetState(string state, string? error)
    {
        lock (_statusLock)
        {
            _state = state;
            _lastError = error;
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_cts is not null)
        {
            await _cts.CancelAsync();
        }

        if (_runTask is not null)
        {
            try
            {
                await _runTask;
            }
            catch (OperationCanceledException)
            {
                // Expected on shutdown.
            }
        }

        _cts?.Dispose();
    }
}
