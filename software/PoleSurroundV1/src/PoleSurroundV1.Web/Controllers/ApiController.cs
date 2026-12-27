using Microsoft.AspNetCore.Mvc;
using PoleSurroundV1.Web.Services;

namespace PoleSurroundV1.Web.Controllers;

[ApiController]
public sealed class ApiController : ControllerBase
{
    private readonly RigState _rig;
    private readonly CameraStatusBoard _status;
    private readonly StitchStats _stats;

    public ApiController(RigState rig, CameraStatusBoard status, StitchStats stats)
    {
        _rig = rig;
        _status = status;
        _stats = stats;
    }

    [HttpGet("/api/status")]
    public IActionResult Status() => Ok(new
    {
        mode = _rig.Options.Mode.ToString(),
        rigVersion = _rig.Current.Version,
        cameras = _rig.ConfiguredCameras.Select(c =>
        {
            var s = _status.For(c.Id);
            return new
            {
                id = c.Id,
                name = c.Name,
                enabled = c.Enabled,
                state = c.Enabled ? s.State : "disabled",
                fps = s.Fps,
                framesReceived = s.FramesReceived,
                lastFrameAt = s.LastFrameAt,
                lastError = s.LastError,
            };
        }),
        stitch = new
        {
            lastRenderMs = _stats.LastRenderMs,
            lastLutBuildMs = _stats.LastLutBuildMs,
            coveragePercent = _stats.CoveragePercent,
            overlapPercent = _stats.OverlapPercent,
        },
    });
}
