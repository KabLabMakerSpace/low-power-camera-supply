using Microsoft.AspNetCore.Mvc;
using PoleView.Web.Services;

namespace PoleView.Web.Controllers;

[Route("stream")]
public sealed class StreamController : Controller
{
    private readonly StitchingPipelineService _pipeline;
    private readonly CalibrationStore _calibrationStore;

    public StreamController(StitchingPipelineService pipeline, CalibrationStore calibrationStore)
    {
        _pipeline = pipeline;
        _calibrationStore = calibrationStore;
    }

    /// <summary>
    /// Live multipart MJPEG stream of the stitched 360° bird's-eye view surrounding the pole.
    /// Consumable directly in HTML &lt;img&gt;, VLC, OBS, Frigate, and Home Assistant.
    /// </summary>
    [HttpGet("birdseye.mjpg")]
    public async Task BirdsEyeMjpeg(CancellationToken ct)
    {
        MjpegStreamWriter.PrepareResponse(Response);

        var latest = _pipeline.LatestStitchedFrame;
        if (latest is not null)
        {
            await MjpegStreamWriter.WriteFrameAsync(Response, latest.JpegBytes, ct);
        }

        while (!ct.IsCancellationRequested)
        {
            CameraFrame nextFrame;
            try
            {
                nextFrame = await _pipeline.WaitForNextStitchedFrameAsync(ct);
            }
            catch (OperationCanceledException)
            {
                break;
            }

            try
            {
                await MjpegStreamWriter.WriteFrameAsync(Response, nextFrame.JpegBytes, ct);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (IOException)
            {
                break;
            }
        }
    }

    /// <summary>
    /// Single JPEG snapshot of the latest stitched bird's-eye view frame.
    /// </summary>
    [HttpGet("birdseye.jpg")]
    public async Task<IActionResult> BirdsEyeSnapshot(CancellationToken ct)
    {
        var frame = _pipeline.LatestStitchedFrame;
        if (frame is null)
        {
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeoutCts.CancelAfter(TimeSpan.FromSeconds(5));
            try
            {
                frame = await _pipeline.WaitForNextStitchedFrameAsync(timeoutCts.Token);
            }
            catch (OperationCanceledException)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable, "Bird's-eye frame not ready yet.");
            }
        }

        Response.Headers.CacheControl = "no-store";
        return File(frame.JpegBytes, "image/jpeg");
    }

    /// <summary>
    /// Live multipart MJPEG passthrough stream for an individual pole camera (by id e.g. 'north' or 0-based index).
    /// </summary>
    [HttpGet("camera/{id}.mjpg")]
    public async Task CameraMjpeg(string id, CancellationToken ct)
    {
        MjpegStreamWriter.PrepareResponse(Response);

        var config = _calibrationStore.GetCurrent();
        int delayMs = Math.Max(30, (int)Math.Round(1000.0 / Math.Max(1, config.TargetFps)));
        CameraFrame? lastSent = null;

        while (!ct.IsCancellationRequested)
        {
            var frame = _pipeline.GetCameraFrame(id);
            if (frame is not null && !ReferenceEquals(frame, lastSent))
            {
                lastSent = frame;
                try
                {
                    await MjpegStreamWriter.WriteFrameAsync(Response, frame.JpegBytes, ct);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (IOException)
                {
                    break;
                }
            }

            try
            {
                await Task.Delay(delayMs, ct);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    /// <summary>
    /// Single JPEG snapshot from an individual pole camera.
    /// </summary>
    [HttpGet("camera/{id}.jpg")]
    public async Task<IActionResult> CameraSnapshot(string id, CancellationToken ct)
    {
        var frame = _pipeline.GetCameraFrame(id);
        if (frame is null)
        {
            // Give newly started workers a brief moment to emit their first frame.
            for (int i = 0; i < 20 && frame is null && !ct.IsCancellationRequested; i++)
            {
                await Task.Delay(100, ct);
                frame = _pipeline.GetCameraFrame(id);
            }
        }

        if (frame is null)
        {
            return NotFound($"No frame available for camera '{id}'.");
        }

        Response.Headers.CacheControl = "no-store";
        return File(frame.JpegBytes, "image/jpeg");
    }
}
