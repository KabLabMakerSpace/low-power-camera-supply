using Microsoft.AspNetCore.Mvc;
using PoleView.Web.Models;
using PoleView.Web.Services;

namespace PoleView.Web.Controllers;

public sealed class CalibrationController : Controller
{
    private readonly CalibrationStore _calibrationStore;

    public CalibrationController(CalibrationStore calibrationStore)
    {
        _calibrationStore = calibrationStore;
    }

    public IActionResult Index()
    {
        var vm = new CalibrationViewModel
        {
            Config = _calibrationStore.GetCurrent()
        };
        return View(vm);
    }
}
