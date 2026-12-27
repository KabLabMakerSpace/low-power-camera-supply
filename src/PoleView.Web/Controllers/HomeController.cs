using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using PoleView.Web.Models;
using PoleView.Web.Services;

namespace PoleView.Web.Controllers;

public sealed class HomeController : Controller
{
    private readonly CalibrationStore _calibrationStore;
    private readonly StitchingPipelineService _pipeline;

    public HomeController(CalibrationStore calibrationStore, StitchingPipelineService pipeline)
    {
        _calibrationStore = calibrationStore;
        _pipeline = pipeline;
    }

    public IActionResult Index()
    {
        var vm = new DashboardViewModel
        {
            Config = _calibrationStore.GetCurrent(),
            Status = _pipeline.GetStatus()
        };
        return View(vm);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
