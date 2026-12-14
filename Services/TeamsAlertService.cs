
using System.Text;
using System.Text.Json;
using FHH_Demo_WinCC.Models;

namespace FHH_Demo_WinCC.Services
{
    public class TeamsAlertService : ITeamsAlertService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<TeamsAlertService> _logger;
        private readonly IHttpClientFactory _httpClientFactory;

        // Stores alerts that have already been sent.
        private readonly HashSet<string> _sentAlerts = new();

        // Prevents simultaneous updates to alert collections.
        private readonly SemaphoreSlim _semaphore = new(1, 1);

        public TeamsAlertService(
            IConfiguration configuration,
            ILogger<TeamsAlertService> logger,
            IHttpClientFactory httpClientFactory)
        {
            _configuration = configuration;
            _logger = logger;
            _httpClientFactory = httpClientFactory;
        }

        // Sends a message to the Teams channel using Workflow Webhook.
        private async Task SendTeamsMessageAsync(
            string title,
            string message)
        {
            string webhookUrl =
                _configuration["Teams:WorkflowWebhookUrl"]
                ?? throw new InvalidOperationException(
                    "Teams:WorkflowWebhookUrl is missing from configuration.");

            var payload = new
            {
                type = "message",
                attachments = new[]
                {
                    new
                    {
                        contentType =
                            "application/vnd.microsoft.card.adaptive",
                        contentUrl = (string?)null,
                        content = new
                        {
                            type = "AdaptiveCard",
                            version = "1.4",
                            body = new object[]
                            {
                                new
                                {
                                    type = "TextBlock",
                                    text = title,
                                    weight = "Bolder",
                                    size = "Large",
                                    wrap = true
                                },
                                new
                                {
                                    type = "TextBlock",
                                    text = message,
                                    wrap = true
                                }
                            }
                        }
                    }
                }
            };

            string json = JsonSerializer.Serialize(payload);

            using var content = new StringContent(
                json,
                Encoding.UTF8,
                "application/json");

            var httpClient = _httpClientFactory.CreateClient();

            using var response = await httpClient.PostAsync(
                webhookUrl,
                content);

            string responseContent =
                await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException(
                    $"Teams webhook failed: {response.StatusCode}. " +
                    responseContent);
            }
        }

        // Detects machine stop and sends only one alert per stop event.
        public async Task CheckAndSendAlertsAsync(
            MachineLiveData machine,
            LIRReport? report = null)
        {
            if (machine == null)
                return;

            string machineName = machine.MachineName;
            string alertKey = $"{machineName}|Machine Stopped";

            await _semaphore.WaitAsync();

            try
            {
                // Machine is running: reset the previous stop event.
                if (machine.MachineStatus == 1)
                {
                    _sentAlerts.Remove(alertKey);

                    _logger.LogInformation(
                        "{MachineName} is running. Teams stop alert reset.",
                        machineName);

                    return;
                }

                // Ignore unexpected status values.
                if (machine.MachineStatus != 0)
                {
                    _logger.LogWarning(
                        "Invalid machine status for {MachineName}: {Status}",
                        machineName,
                        machine.MachineStatus);

                    return;
                }

                // Alert has already been sent for this stop event.
                if (_sentAlerts.Contains(alertKey))
                {
                    _logger.LogInformation(
                        "Teams alert already sent for {MachineName}. Skipping duplicate.",
                        machineName);

                    return;
                }

                string message = $@"
Machine Name: {machineName}

Machine Status: STOPPED

Machine Readings:
Temperature: {machine.Temperature}
Pressure: {machine.Pressure}
Vibration: {machine.Vibration}
Motor RPM: {machine.MotorRPM}
Production Count: {machine.ProductionCount}
Rejected Products: {machine.RejectedProducts}
Machine Speed: {machine.MachineSpeed}

Alert Time: {DateTime.Now:dd-MMM-yyyy hh:mm:ss tt}

Please investigate the machine and take necessary action.
";

                // Send notification to Teams.
                await SendTeamsMessageAsync(
                    $"Machine Stopped Alert - {machineName}",
                    message);

                // Mark alert only after successful notification.
                _sentAlerts.Add(alertKey);

                _logger.LogInformation(
                    "Machine stopped alert sent successfully for {MachineName}.",
                    machineName);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to send Teams alert for {MachineName}.",
                    machineName);

                throw;
            }
            finally
            {
                _semaphore.Release();
            }
        }

        // Sends a test notification to the Teams channel.
        public async Task SendTestMessageAsync()
        {
            await SendTeamsMessageAsync(
                "FineHH - Teams Integration Test",
                $"Teams integration is working successfully.\n\n" +
                $"Test Time: {DateTime.Now:dd-MMM-yyyy hh:mm:ss tt}");

            _logger.LogInformation(
                "Teams test message sent successfully.");
        }
    }
}
