
using FHH_Demo_WinCC.Services;
using Microsoft.AspNetCore.Mvc;

namespace FHH_Demo_WinCC.Controllers
{
    public class HomeController : Controller
    {
        private readonly WinCCRestService _winCCRestService;
        private readonly EmailAlertService _emailAlertService;
        private readonly ILogger<HomeController> _logger;

        public HomeController(
            WinCCRestService winCCRestService,
            EmailAlertService emailAlertService,
            ILogger<HomeController> logger)
        {
            _winCCRestService = winCCRestService;
            _emailAlertService = emailAlertService;
            _logger = logger;
        }

        // Dashboard
        public async Task<IActionResult> Index()
        {
            var machineData =
                await _winCCRestService.GetMachineDataAsync();

            if (machineData == null)
            {
                ViewBag.Error = "Unable to fetch data from WinCC.";
                return View();
            }

            return View(machineData);
        }

        // Refresh only machine data Partial View
        [HttpGet]
        public async Task<IActionResult> GetMachineLivePartial()
        {
            try
            {
                var machineData =
                    await _winCCRestService.GetMachineDataAsync();

                if (machineData == null)
                {
                    return StatusCode(503);
                }

                return PartialView(
                    "_MachineLiveData",
                    machineData
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to refresh machine live data.");

                return StatusCode(500);
            }
        }

        // Send test email
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendTestEmail()
        {
            try
            {
                await _emailAlertService.SendTestEmailAsync();

                TempData["EmailSuccess"] =
                    "Test email sent successfully! Please check your inbox.";
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Test email request failed.");

                TempData["EmailError"] =
                    "Unable to send test email. Please check SMTP configuration and application logs.";
            }

            return RedirectToAction("Index");
        }
    }
}
