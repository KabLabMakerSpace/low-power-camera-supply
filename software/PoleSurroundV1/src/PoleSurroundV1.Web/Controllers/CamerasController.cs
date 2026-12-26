using Microsoft.AspNetCore.Mvc;
using PoleSurroundV1.Core.Capture;
using PoleSurroundV1.Core.Configuration;
using PoleSurroundV1.Web.Services;
using PoleSurroundV1.Web.ViewModels;

namespace PoleSurroundV1.Web.Controllers;

/// <summary>Shows the four configured cameras, where they point, and whether frames are arriving.</summary>
public sealed class CamerasController : Controller
{
    private readonly RigState _rig;
    private readonly CameraStatusBoard _status;
    private readonly StitchStats _stats;

    public CamerasController(RigState rig, CameraStatusBoard status, StitchStats stats)
    {
        _rig = rig;
        _status = status;
        _stats = stats;
    }

    public IActionResult Index()
    {
        var o = _rig.Options;
        var rows = o.Cameras.Select(c => new CameraRow
        {
            Configured = c,
            Effective = _rig.Effective(c.Id)!,
            Status = _status.For(c.Id),
            SourceShown = o.Mode == CaptureMode.Simulated ? "simulated yard" : FfmpegArguments.Redact(c.Source),
        }).ToList();
        return View(new CamerasViewModel { Options = o, Rows = rows, Stats = _stats });
    }
}
