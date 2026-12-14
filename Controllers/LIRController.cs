
using FHH_Demo_WinCC.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FHH_Demo_WinCC.Controllers
{
    public class LIRController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<LIRController> _logger;

        public LIRController(
            ApplicationDbContext context,
            ILogger<LIRController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // Display all LIR reports
        public async Task<IActionResult> Index()
        {
            try
            {
                var reports = await _context.LIRReports
                    .AsNoTracking()
                    .OrderByDescending(r => r.GeneratedAt)
                    .Select(r => new
                    {
                        r.Id,
                        r.ReportNumber,
                        r.MachineName,
                        r.MachineStopDateTime,
                        r.GeneratedAt,
                        r.EmailSent
                    })
                    .ToListAsync();

                return View(reports);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading LIR reports.");

                TempData["Error"] = "Unable to load LIR reports.";

                return View(new List<object>());
            }
        }

        // View PDF in browser
        [HttpGet]
        public async Task<IActionResult> ViewReport(int id)
        {
            var report = await _context.LIRReports
                .AsNoTracking()
                .Where(r => r.Id == id)
                .Select(r => new
                {
                    r.PdfFile,
                    r.PdfFileName
                })
                .FirstOrDefaultAsync();

            if (report == null || report.PdfFile == null ||
                report.PdfFile.Length == 0)
            {
                return NotFound("LIR report PDF not found.");
            }

            return File(
                report.PdfFile,
                "application/pdf"
            );
        }

        // Download PDF
        [HttpGet]
        public async Task<IActionResult> DownloadReport(int id)
        {
            var report = await _context.LIRReports
                .AsNoTracking()
                .Where(r => r.Id == id)
                .Select(r => new
                {
                    r.PdfFile,
                    r.PdfFileName
                })
                .FirstOrDefaultAsync();

            if (report == null || report.PdfFile == null ||
                report.PdfFile.Length == 0)
            {
                return NotFound("LIR report PDF not found.");
            }

            return File(
                report.PdfFile,
                "application/pdf",
                report.PdfFileName
            );
        }
    }
}
