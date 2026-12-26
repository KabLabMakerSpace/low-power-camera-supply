using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using PoleSurroundV1.Web.Models;
using PoleSurroundV1.Web.Services;
using PoleSurroundV1.Web.ViewModels;

namespace PoleSurroundV1.Web.Controllers;

public sealed class HomeController : Controller
{
    private readonly RigState _rig;

    public HomeController(RigState rig) => _rig = rig;

    /// <summary>Live page: the stitched view (bird's-eye top-down by default, or the surround strip) and the four camera tiles.</summary>
    public IActionResult Index(string? mode)
    {
        mode = FeedHub.IsStitchedMode(mode ?? "") ? mode!.ToLowerInvariant() : FeedHub.TopDown;
        var o = _rig.Options;
        var effective = _rig.Current.Cameras;
        var model = new LiveViewModel
        {
            Mode = mode,
            CaptureMode = o.Mode.ToString(),
            AspectRatio = mode == FeedHub.TopDown ? 1.0 : (double)o.Panorama.Width / o.Panorama.Height,
            RangeM = o.TopDown.RangeM,
            Labels = LiveViewModel.BuildLabels(mode, o, effective),
            Cameras = o.Cameras.Select(c => new CameraTile(c.Id, c.Name, _rig.Effective(c.Id)!.YawDeg, c.Enabled)).ToList(),
        };
        return View(model);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
