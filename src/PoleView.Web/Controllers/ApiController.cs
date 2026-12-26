using Microsoft.AspNetCore.Mvc;
using PoleView.Web.Models;
using PoleView.Web.Services;

namespace PoleView.Web.Controllers;

[ApiController]
[Route("api")]
public sealed class ApiController : ControllerBase
{
    private readonly CalibrationStore _calibrationStore;
    private readonly StitchingPipelineService _pipeline;

    public ApiController(CalibrationStore calibrationStore, StitchingPipelineService pipeline)
    {
        _calibrationStore = calibrationStore;
        _pipeline = pipeline;
    }

    [HttpGet("status")]
    public ActionResult<StitcherStatus> GetStatus()
        => Ok(_pipeline.GetStatus());

    [HttpGet("config")]
    public ActionResult<BirdsEyeConfig> GetConfig()
        => Ok(_calibrationStore.GetCurrent());

    [HttpPut("config")]
    public ActionResult<BirdsEyeConfig> UpdateConfig([FromBody] BirdsEyeConfig config)
    {
        if (config is null)
        {
            return BadRequest("Configuration payload is required.");
        }

        var updated = _calibrationStore.Update(config);
        return Ok(updated);
    }

    [HttpPost("config/overlays")]
    public ActionResult<BirdsEyeConfig> UpdateOverlays([FromBody] OverlayToggleRequest request)
    {
        var current = _calibrationStore.GetCurrent();
        if (request.ShowCompassOverlay.HasValue)
        {
            current.ShowCompassOverlay = request.ShowCompassOverlay.Value;
        }
        if (request.ShowRangeRings.HasValue)
        {
            current.ShowRangeRings = request.ShowRangeRings.Value;
        }
        if (request.ShowSeamGuides.HasValue)
        {
            current.ShowSeamGuides = request.ShowSeamGuides.Value;
        }

        var updated = _calibrationStore.Update(current);
        return Ok(updated);
    }

    [HttpPost("config/reset")]
    public ActionResult<BirdsEyeConfig> ResetConfig()
        => Ok(_calibrationStore.ResetToDefaults());
}

public sealed class OverlayToggleRequest
{
    public bool? ShowCompassOverlay { get; set; }
    public bool? ShowRangeRings { get; set; }
    public bool? ShowSeamGuides { get; set; }
}
