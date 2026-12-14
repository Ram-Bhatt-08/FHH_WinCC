
using FHH_Demo_WinCC.Data;
using FHH_Demo_WinCC.Models;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace FHH_Demo_WinCC.Services
{
    public class LIRReportService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<LIRReportService> _logger;

        static LIRReportService()
        {
            QuestPDF.Settings.License = LicenseType.Community;
        }

        public LIRReportService(
            ApplicationDbContext context,
            ILogger<LIRReportService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<LIRReport> GenerateAndSaveReportAsync(
            MachineLiveData machine)
        {
            if (machine == null)
                throw new ArgumentNullException(nameof(machine));

            try
            {
                string reportNumber =
                    $"LIR-{DateTime.UtcNow:yyyyMMddHHmmssfff}";

                List<string> alarms = new();

                if (machine.HighTemperatureAlarm)
                    alarms.Add("High Temperature Alarm");

                if (machine.LowPressureAlarm)
                    alarms.Add("Low Pressure Alarm");

                string alarmDetails = alarms.Count > 0
                    ? string.Join(", ", alarms)
                    : "No active alarms reported by WinCC.";

                DateTime stopTime = machine.RecordedAt == default
                    ? DateTime.UtcNow
                    : machine.RecordedAt;

                var report = new LIRReport
                {
                    ReportNumber = reportNumber,
                    MachineName = machine.MachineName,
                    MachineStopDateTime = stopTime,

                    Temperature = machine.Temperature,
                    Pressure = machine.Pressure,
                    MotorRPM = machine.MotorRPM,
                    Vibration = machine.Vibration,

                    ProductionCount = machine.ProductionCount,
                    RejectedProducts = machine.RejectedProducts,
                    MachineSpeed = machine.MachineSpeed,

                    MachineStatus = machine.MachineStatus == 0
                        ? "Stopped"
                        : "Running",

                    AlarmDetails = alarmDetails,
                    GeneratedAt = DateTime.UtcNow,
                    EmailSent = false
                };

                // Generate PDF
                byte[] pdfBytes = GeneratePdf(report);

                report.PdfFile = pdfBytes;
                report.PdfFileName = $"{reportNumber}.pdf";

                // Save report in SQL Server
                _context.LIRReports.Add(report);

                await _context.SaveChangesAsync();

                _logger.LogInformation(
                    "LIR report {ReportNumber} generated and saved successfully.",
                    report.ReportNumber);

                return report;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error generating or saving LIR report for {MachineName}.",
                    machine.MachineName);

                throw;
            }
        }

        private byte[] GeneratePdf(LIRReport report)
        {
            return QuestPDF.Fluent.Document.Create(document =>
            {
                document.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(40);

                    page.DefaultTextStyle(style =>
                        style.FontSize(10));

                    page.Header().Column(column =>
                    {
                        column.Item()
                            .Text("FINEHH")
                            .FontSize(24)
                            .Bold()
                            .FontColor(Colors.Blue.Darken2);

                        column.Item()
                            .Text("MACHINE INCIDENT REPORT (LIR)")
                            .FontSize(16)
                            .Bold();

                        column.Item()
                            .Text($"Report Number: {report.ReportNumber}")
                            .FontSize(10);

                        column.Item()
                            .PaddingTop(8)
                            .LineHorizontal(1)
                            .LineColor(Colors.Grey.Lighten1);
                    });

                    page.Content()
                        .PaddingVertical(15)
                        .Column(column =>
                        {
                            column.Spacing(10);

                            column.Item()
                                .Text("1. Machine Information")
                                .FontSize(14)
                                .Bold();

                            column.Item().Text(
                                $"Machine Name: {report.MachineName}");

                            column.Item().Text(
                                $"Machine Stop Date & Time: {report.MachineStopDateTime.ToLocalTime():dd-MMM-yyyy hh:mm:ss tt}");

                            column.Item().Text(
                                $"Machine Status: {report.MachineStatus}");

                            column.Item()
                                .PaddingTop(10)
                                .Text("2. Machine Readings")
                                .FontSize(14)
                                .Bold();

                            column.Item().Text(
                                $"Temperature: {report.Temperature} °C");

                            column.Item().Text(
                                $"Pressure: {report.Pressure}");

                            column.Item().Text(
                                $"Motor RPM: {report.MotorRPM}");

                            column.Item().Text(
                                $"Vibration: {report.Vibration}");

                            column.Item().Text(
                                $"Production Count: {report.ProductionCount}");

                            column.Item().Text(
                                $"Rejected Products: {report.RejectedProducts}");

                            column.Item().Text(
                                $"Machine Speed: {report.MachineSpeed}");

                            column.Item()
                                .PaddingTop(10)
                                .Text("3. Alarm Details")
                                .FontSize(14)
                                .Bold();

                            column.Item()
                                .Background(Colors.Grey.Lighten4)
                                .Padding(10)
                                .Text(report.AlarmDetails);

                            column.Item()
                                .PaddingTop(15)
                                .Text(
                                    $"Report Generated At: {report.GeneratedAt.ToLocalTime():dd-MMM-yyyy hh:mm:ss tt}");

                            column.Item()
                                .PaddingTop(15)
                                .Text("Generated automatically by FineHH Machine Monitoring System.")
                                .FontSize(9)
                                .Italic();
                        });

                    page.Footer()
                        .AlignCenter()
                        .Text(text =>
                        {
                            text.Span(
                                "FineHH Machine Monitoring System | Page ");

                            text.CurrentPageNumber();
                        });
                });
            }).GeneratePdf();
        }
    }
}
