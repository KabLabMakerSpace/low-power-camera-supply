using System.Text;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using PoleSurroundV1.Web.Services;

namespace PoleSurroundV1.Web.Controllers;

/// <summary>
/// Live feeds as MJPEG (multipart/x-mixed-replace), which browsers show in an &lt;img&gt; tag and VLC
/// opens as a network stream, plus single JPEG snapshots.
/// </summary>
public sealed class StreamController : Controller
{
    private static readonly TimeSpan FirstFrameWait = TimeSpan.FromSeconds(10);
    private readonly FeedHub _hub;
    private readonly JpegEncoder _encoder;

    public StreamController(FeedHub hub, JpegEncoder encoder)
    {
        _hub = hub;
        _encoder = encoder;
    }

    [HttpGet("/stream/camera/{id}")]
    public Task<IActionResult> Camera(string id) => Mjpeg(_hub.Camera(id), stitched: false);

    [HttpGet("/stream/stitched/{mode}")]
    public Task<IActionResult> Stitched(string mode) => Mjpeg(_hub.Stitched(mode), stitched: true);

    [HttpGet("/snapshot/camera/{id}.jpg")]
    public Task<IActionResult> CameraSnapshot(string id) => Snapshot(_hub.Camera(id), stitched: false);

    [HttpGet("/snapshot/stitched/{mode}.jpg")]
    public Task<IActionResult> StitchedSnapshot(string mode) => Snapshot(_hub.Stitched(mode), stitched: true);

    private async Task<IActionResult> Snapshot(FrameFeed? feed, bool stitched)
    {
        if (feed is null)
            return NotFound();
        var ct = HttpContext.RequestAborted;
        if (stitched)
            feed.Touch();
        if (feed.Version == 0)
        {
            var deadline = DateTime.UtcNow + FirstFrameWait;
            while (feed.Version == 0 && DateTime.UtcNow < deadline)
            {
                if (stitched)
                    feed.Touch();
                await feed.WaitForNewerAsync(0, TimeSpan.FromMilliseconds(500), ct);
            }
        }

        var (jpeg, _) = feed.GetJpeg(_encoder);
        if (jpeg is null)
            return StatusCode(StatusCodes.Status503ServiceUnavailable, "No frame yet.");
        Response.Headers.CacheControl = "no-store";
        return File(jpeg, "image/jpeg");
    }

    private async Task<IActionResult> Mjpeg(FrameFeed? feed, bool stitched)
    {
        if (feed is null)
            return NotFound();

        var ct = HttpContext.RequestAborted;
        Response.ContentType = "multipart/x-mixed-replace; boundary=frame";
        Response.Headers.CacheControl = "no-store";
        HttpContext.Features.Get<IHttpResponseBodyFeature>()?.DisableBuffering();

        long sent = 0;
        try
        {
            while (!ct.IsCancellationRequested)
            {
                if (stitched)
                    feed.Touch();
                long version = await feed.WaitForNewerAsync(sent, TimeSpan.FromSeconds(2), ct);
                if (version <= sent)
                    continue;
                var (jpeg, jpegVersion) = feed.GetJpeg(_encoder);
                if (jpeg is null)
                    continue;
                sent = jpegVersion;

                var header = Encoding.ASCII.GetBytes(
                    $"--frame\r\nContent-Type: image/jpeg\r\nContent-Length: {jpeg.Length}\r\n\r\n");
                await Response.Body.WriteAsync(header, ct);
                await Response.Body.WriteAsync(jpeg, ct);
                await Response.Body.WriteAsync("\r\n"u8.ToArray(), ct);
                await Response.Body.FlushAsync(ct);
            }
        }
        catch (OperationCanceledException)
        {
            // Viewer went away.
        }
        catch (IOException)
        {
            // Connection dropped.
        }
        return new EmptyResult();
    }
}
