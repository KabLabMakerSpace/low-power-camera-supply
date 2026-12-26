using System.ComponentModel;
using System.Diagnostics;
using PoleSurroundV1.Core.Capture;
using PoleSurroundV1.Core.Configuration;
using PoleSurroundV1.Core.Imaging;
using PoleSurroundV1.Core.Simulation;

namespace PoleSurroundV1.Web.Services;

/// <summary>
/// Keeps every enabled camera's feed filled with frames: from ffmpeg (RTSP or a video file) or,
/// in Simulated mode, from the synthetic yard.
/// </summary>
public sealed class CaptureService : BackgroundService
{
    private readonly RigState _rig;
    private readonly FeedHub _hub;
    private readonly CameraStatusBoard _status;
    private readonly ILogger<CaptureService> _logger;

    public CaptureService(RigState rig, FeedHub hub, CameraStatusBoard status, ILogger<CaptureService> logger)
    {
        _rig = rig;
        _hub = hub;
        _status = status;
        _logger = logger;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var options = _rig.Options;
        foreach (var cam in options.Cameras.Where(c => !c.Enabled))
            _status.For(cam.Id).State = "disabled";

        return options.Mode == CaptureMode.Simulated
            ? Task.Run(() => RunSimulationAsync(stoppingToken), stoppingToken)
            : Task.WhenAll(options.Cameras.Where(c => c.Enabled).Select(c => Task.Run(() => RunFfmpegAsync(c, stoppingToken), stoppingToken)));
    }

    private async Task RunSimulationAsync(CancellationToken ct)
    {
        var options = _rig.Options;
        var world = new SimulatedWorld(options.Simulation);
        var started = Stopwatch.StartNew();
        int builtVersion = -1;
        var renderers = new List<SimulatedCameraRenderer>();
        foreach (var cam in options.Cameras.Where(c => c.Enabled))
        {
            var s = _status.For(cam.Id);
            s.Source = "simulated yard";
            s.State = "starting";
        }

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1.0 / options.CaptureFps));
        try
        {
            do
            {
                var snapshot = _rig.Current;
                if (snapshot.Version != builtVersion)
                {
                    // Calibration moves where the simulated cameras look, so re-render their static scenes.
                    renderers = snapshot.Models.Select(m => new SimulatedCameraRenderer(m, world)).ToList();
                    builtVersion = snapshot.Version;
                }

                double t = started.Elapsed.TotalSeconds;
                for (int i = 0; i < renderers.Count; i++)
                {
                    var id = snapshot.Cameras[i].Id;
                    var frame = renderers[i].Render(t);
                    frame.Timestamp = DateTimeOffset.UtcNow;
                    _hub.Camera(id)?.Publish(frame);
                    _status.For(id).OnFrame();
                }
            }
            while (await timer.WaitForNextTickAsync(ct));
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
        }
    }

    private async Task RunFfmpegAsync(CameraOptions cam, CancellationToken ct)
    {
        var options = _rig.Options;
        var status = _status.For(cam.Id);
        var feed = _hub.Camera(cam.Id)!;
        status.Source = FfmpegArguments.Redact(cam.Source);
        int w = options.CaptureWidth, h = options.CaptureHeight;
        var backoff = TimeSpan.FromSeconds(2);

        while (!ct.IsCancellationRequested)
        {
            status.State = "connecting";
            var psi = new ProcessStartInfo(options.FfmpegPath)
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                RedirectStandardInput = false,
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            foreach (var arg in FfmpegArguments.Build(cam.Source, w, h, options.CaptureFps))
                psi.ArgumentList.Add(arg);

            Process? process = null;
            try
            {
                process = Process.Start(psi) ?? throw new InvalidOperationException("ffmpeg did not start.");
                _logger.LogInformation("Camera {Id}: ffmpeg started for {Source}", cam.Id, status.Source);
                var errors = DrainErrorsAsync(process, cam.Id, status);
                var stream = process.StandardOutput.BaseStream;

                // ffmpeg's -re stops pacing after the first loop of a file, so replayed files are paced here.
                // Not reading the pipe makes ffmpeg wait, so this holds the whole chain to CaptureFps.
                bool pace = !FfmpegArguments.IsNetworkStream(cam.Source);
                var period = TimeSpan.FromSeconds(1.0 / options.CaptureFps);
                var clock = Stopwatch.StartNew();
                var due = TimeSpan.Zero;

                while (true)
                {
                    var buffer = new byte[w * h * 3];
                    if (!await RawFrameReader.ReadFrameAsync(stream, buffer, ct))
                        break;
                    feed.Publish(new RgbFrame(w, h, buffer) { Timestamp = DateTimeOffset.UtcNow });
                    status.OnFrame();
                    backoff = TimeSpan.FromSeconds(2);

                    if (pace)
                    {
                        due += period;
                        var wait = due - clock.Elapsed;
                        if (wait > TimeSpan.Zero)
                            await Task.Delay(wait, ct);
                        else if (wait < -period)
                            due = clock.Elapsed; // fell behind; don't try to catch up
                    }
                }

                await errors;
                status.LastError ??= "Stream ended.";
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                break;
            }
            catch (Win32Exception ex)
            {
                status.LastError = $"Could not start ffmpeg at '{options.FfmpegPath}': {ex.Message}. Install ffmpeg or set PoleRig:FfmpegPath.";
                _logger.LogError("Camera {Id}: {Error}", cam.Id, status.LastError);
            }
            catch (Exception ex)
            {
                status.LastError = ex.Message;
                _logger.LogWarning(ex, "Camera {Id}: capture failed", cam.Id);
            }
            finally
            {
                StopProcess(process);
            }

            status.State = "reconnecting";
            try
            {
                await Task.Delay(backoff, ct);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            backoff = TimeSpan.FromSeconds(Math.Min(30, backoff.TotalSeconds * 2));
        }

        status.State = "stopped";
    }

    private async Task DrainErrorsAsync(Process process, string id, CameraStatus status)
    {
        try
        {
            string? line;
            while ((line = await process.StandardError.ReadLineAsync()) is not null)
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;
                var clean = FfmpegArguments.Redact(line.Trim());
                status.LastError = clean;
                _logger.LogWarning("Camera {Id}: ffmpeg: {Line}", id, clean);
            }
        }
        catch (Exception)
        {
            // The process is going away; nothing more to read.
        }
    }

    private static void StopProcess(Process? process)
    {
        if (process is null)
            return;
        try
        {
            if (!process.HasExited)
                process.Kill(entireProcessTree: true);
        }
        catch (InvalidOperationException)
        {
        }
        process.Dispose();
    }
}
