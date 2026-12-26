using Microsoft.AspNetCore.Mvc;
using PoleSurroundV1.Web.Services;
using PoleSurroundV1.Web.ViewModels;

namespace PoleSurroundV1.Web.Controllers;

/// <summary>
/// Nudge each camera's yaw, tilt, roll and field of view while watching the stitched view, then save the
/// values to the calibration file so they survive a restart.
/// </summary>
public sealed class CalibrateController : Controller
{
    private readonly RigState _rig;

    public CalibrateController(RigState rig) => _rig = rig;

    public IActionResult Index(string? mode) => View(Build(mode, TempData["Message"] as string, TempData["Error"] as string));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Apply(CalibrationForm form, string? mode)
    {
        try
        {
            _rig.Apply(form.Id, form.ToCalibration());
            TempData["Message"] = $"Applied changes to {form.Id}. Save to keep them after a restart.";
        }
        catch (Exception ex) when (ex is ArgumentException or KeyNotFoundException)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index), new { mode });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Save(string? mode)
    {
        try
        {
            _rig.Save();
            TempData["Message"] = $"Saved to {_rig.CalibrationPath}.";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            TempData["Error"] = $"Could not save: {ex.Message}";
        }
        return RedirectToAction(nameof(Index), new { mode });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Reset(string? mode)
    {
        _rig.ResetToConfigured();
        TempData["Message"] = "Back to the appsettings.json values. Save to clear the calibration file too.";
        return RedirectToAction(nameof(Index), new { mode });
    }

    private CalibrateViewModel Build(string? mode, string? message, string? error) => new()
    {
        Mode = FeedHub.IsStitchedMode(mode ?? "") ? mode!.ToLowerInvariant() : FeedHub.Surround,
        Cameras = _rig.ConfiguredCameras
            .Where(c => c.Enabled)
            .Select(c => (c, CalibrationForm.From(_rig.Effective(c.Id)!)))
            .ToList(),
        HasUnsavedChanges = _rig.HasUnsavedChanges,
        CalibrationPath = _rig.CalibrationPath,
        Message = message,
        Error = error,
    };
}
