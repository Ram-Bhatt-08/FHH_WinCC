
using FHH_Demo_WinCC.Data;
using FHH_Demo_WinCC.Models;
using FHH_Demo_WinCC.Services;

namespace FHH_Demo_WinCC.Services
{
    public class WinCCBackgroundService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IConfiguration _configuration;
        private readonly ILogger<WinCCBackgroundService> _logger;

        // Tracks machines for which a stop report has already been generated.
        private readonly HashSet<string> _reportedStoppedMachines =
            new(StringComparer.OrdinalIgnoreCase);

        public WinCCBackgroundService(
            IServiceScopeFactory scopeFactory,
            IConfiguration configuration,
            ILogger<WinCCBackgroundService> logger)
        {
            _scopeFactory = scopeFactory;
            _configuration = configuration;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(
            CancellationToken stoppingToken)
        {
            int interval = _configuration.GetValue<int>(
                "WinCC:PollingIntervalSeconds", 1);

            _logger.LogInformation(
                "WinCC Background Service Started.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using (var scope = _scopeFactory.CreateScope())
                    {
                        // Resolve required services.
                        var winCCService = scope.ServiceProvider
                            .GetRequiredService<WinCCRestService>();

                        var dbContext = scope.ServiceProvider
                            .GetRequiredService<ApplicationDbContext>();

                        var emailAlertService = scope.ServiceProvider
                            .GetRequiredService<EmailAlertService>();

                        var teamsAlertService = scope.ServiceProvider
                            .GetRequiredService<ITeamsAlertService>();

                        var lirReportService = scope.ServiceProvider
                            .GetRequiredService<LIRReportService>();

                        // Step 1: Read live data from WinCC.
                        var machine =
                            await winCCService.GetMachineDataAsync();

                        if (machine == null)
                        {
                            _logger.LogWarning(
                                "No machine data received from WinCC.");
                        }
                        else
                        {
                            // Step 2: Set reading timestamp.
                            machine.RecordedAt = DateTime.UtcNow;

                            // Step 3: Save readings into SQL Server.
                            dbContext.MachineReadings.Add(machine);

                            await dbContext.SaveChangesAsync(
                                stoppingToken);

                            _logger.LogInformation(
                                "Machine data saved successfully. Machine: {MachineName}, Temperature: {Temperature}, Pressure: {Pressure}, Status: {Status}",
                                machine.MachineName,
                                machine.Temperature,
                                machine.Pressure,
                                machine.MachineStatus);

                            LIRReport? generatedReport = null;

                            string machineName = machine.MachineName;

                            // Step 4: Check machine status.
                            if (machine.MachineStatus == 0)
                            {
                                // Generate only one report per stop event.
                                if (_reportedStoppedMachines.Add(machineName))
                                {
                                    _logger.LogWarning(
                                        "Machine {MachineName} stopped. Generating LIR report.",
                                        machineName);

                                    try
                                    {
                                        // Step 5: Generate PDF and save in SQL Server.
                                        generatedReport =
                                            await lirReportService.GenerateAndSaveReportAsync(
                                                machine);

                                        _logger.LogInformation(
                                            "LIR report generated and saved successfully. Report Number: {ReportNumber}",
                                            generatedReport.ReportNumber);
                                    }
                                    catch (Exception ex)
                                    {
                                        // Allow report generation to retry.
                                        _reportedStoppedMachines.Remove(
                                            machineName);

                                        _logger.LogError(
                                            ex,
                                            "Failed to generate LIR report for {MachineName}.",
                                            machineName);
                                    }
                                }
                            }
                            else if (machine.MachineStatus == 1)
                            {
                                // Machine restarted.
                                // Allow a new report for its next stop event.
                                _reportedStoppedMachines.Remove(machineName);

                                _logger.LogInformation(
                                    "Machine {MachineName} is running.",
                                    machineName);
                            }
                            else
                            {
                                _logger.LogWarning(
                                    "Invalid machine status for {MachineName}: {Status}",
                                    machineName,
                                    machine.MachineStatus);
                            }

                            // Step 6: Send stop alert through Email.
                            // Email failure should not block Teams notification.
                            try
                            {
                                await emailAlertService.CheckAndSendAlertsAsync(
                                    machine,
                                    generatedReport);
                            }
                            catch (Exception ex)
                            {
                                _logger.LogError(
                                    ex,
                                    "Failed to send email alert for {MachineName}.",
                                    machineName);
                            }

                            // Step 7: Send stop alert through Microsoft Teams.
                            // Teams failure should not block Email notification.
                            try
                            {
                                await teamsAlertService.CheckAndSendAlertsAsync(
                                    machine,
                                    generatedReport);
                            }
                            catch (Exception ex)
                            {
                                _logger.LogError(
                                    ex,
                                    "Failed to send Teams alert for {MachineName}.",
                                    machineName);
                            }
                        }
                    }
                }
                catch (OperationCanceledException)
                    when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Error while reading, saving or processing machine data.");
                }

                // Step 8: Wait before the next polling cycle.
                try
                {
                    await Task.Delay(
                        TimeSpan.FromSeconds(Math.Max(1, interval)),
                        stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }

            _logger.LogInformation(
                "WinCC Background Service Stopped.");
        }
    }
}
