
using FHH_Demo_WinCC.Data;
using FHH_Demo_WinCC.Models;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.EntityFrameworkCore;
using MimeKit;

namespace FHH_Demo_WinCC.Services
{
    public class EmailAlertService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<EmailAlertService> _logger;
        private readonly IServiceScopeFactory _scopeFactory;

        // Stores alerts that have already been sent.
        private readonly HashSet<string> _sentAlerts = new();

        // Keeps reports available for email retry if SMTP fails.
        private readonly Dictionary<string, LIRReport> _pendingReports = new();

        // Prevents simultaneous updates to alert collections.
        private readonly SemaphoreSlim _semaphore = new(1, 1);

        public EmailAlertService(
            IConfiguration configuration,
            ILogger<EmailAlertService> logger,
            IServiceScopeFactory scopeFactory)
        {
            _configuration = configuration;
            _logger = logger;
            _scopeFactory = scopeFactory;
        }

        // Common method to send an email, optionally with a PDF attachment.
        private async Task SendEmailAsync(
            string subject,
            string body,
            LIRReport? report = null)
        {
            string smtpServer =
                _configuration["EmailSettings:Host"]
                ?? throw new InvalidOperationException("SMTP Host is missing.");

            int port = _configuration.GetValue<int>("EmailSettings:Port");

            string username =
                _configuration["EmailSettings:Username"]
                ?? throw new InvalidOperationException("Email Username is missing.");

            string password =
                _configuration["EmailSettings:Password"]
                ?? throw new InvalidOperationException("Email Password is missing.");

            string senderEmail =
                _configuration["EmailSettings:FromEmail"]
                ?? throw new InvalidOperationException("FromEmail is missing.");

            string senderName =
                _configuration["EmailSettings:FromName"]
                ?? "FineHH Machine Monitoring";

            string receiverEmail =
                _configuration["EmailSettings:ReceiverEmail"]
                ?? throw new InvalidOperationException("ReceiverEmail is missing.");

            var message = new MimeMessage();

            message.From.Add(
                new MailboxAddress(senderName, senderEmail));

            message.To.Add(
                MailboxAddress.Parse(receiverEmail));

            message.Subject = subject;

            var bodyBuilder = new BodyBuilder
            {
                TextBody = body
            };

            // Attach the generated LIR PDF.
            if (report != null &&
                report.PdfFile != null &&
                report.PdfFile.Length > 0)
            {
                string fileName = string.IsNullOrWhiteSpace(report.PdfFileName)
                    ? $"{report.ReportNumber}.pdf"
                    : report.PdfFileName;

                bodyBuilder.Attachments.Add(
                    fileName,
                    report.PdfFile,
                    new ContentType("application", "pdf"));
            }

            message.Body = bodyBuilder.ToMessageBody();

            using var client = new SmtpClient();

            await client.ConnectAsync(
                smtpServer,
                port,
                SecureSocketOptions.StartTls);

            await client.AuthenticateAsync(username, password);

            await client.SendAsync(message);

            await client.DisconnectAsync(true);
        }

        // Updates EmailSent in SQL Server after successful email delivery.
        private async Task MarkReportEmailSentAsync(LIRReport report)
        {
            using var scope = _scopeFactory.CreateScope();

            var dbContext = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            var savedReport = await dbContext.LIRReports
                .FirstOrDefaultAsync(r => r.Id == report.Id);

            if (savedReport != null)
            {
                savedReport.EmailSent = true;

                await dbContext.SaveChangesAsync();
            }

            report.EmailSent = true;
        }

        // Sends machine stopped alert with the LIR PDF attachment.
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
                    _pendingReports.Remove(machineName);

                    _logger.LogInformation(
                        "{MachineName} is running. Stop alert reset.",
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
                    return;

                // Keep the newly generated report for this machine.
                if (report != null)
                {
                    _pendingReports[machineName] = report;
                }

                // Wait until an LIR report is available.
                if (!_pendingReports.TryGetValue(
                    machineName, out var pendingReport))
                {
                    _logger.LogWarning(
                        "LIR report is not available yet for {MachineName}. Email will be retried later.",
                        machineName);

                    return;
                }

                string body = $@"
Dear Admin,

A machine stopped alert has been detected in FineHH Machine Monitoring System.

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

The LIR (Loss Incident Report) PDF is attached to this email.

Please investigate the machine and take necessary action.

Regards,
FineHH Machine Monitoring System
";

                // Send email with LIR PDF attachment.
                await SendEmailAsync(
                    $"Machine Stopped Alert - {machineName}",
                    body,
                    pendingReport);

                // Update EmailSent in SQL Server.
                await MarkReportEmailSentAsync(pendingReport);

                // Mark alert only after email and database update succeed.
                _sentAlerts.Add(alertKey);
                _pendingReports.Remove(machineName);

                _logger.LogInformation(
                    "Machine stopped alert with LIR PDF sent successfully for {MachineName}.",
                    machineName);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to send machine stopped alert with LIR report for {MachineName}.",
                    machineName);

                // Keep the pending report so the next polling cycle can retry.
                throw;
            }
            finally
            {
                _semaphore.Release();
            }
        }

        // Manual test email without an attachment.
        public async Task SendTestEmailAsync()
        {
            try
            {
                string body = $@"
Dear Admin,

This is a test email from FineHH Machine Monitoring System.

Your SMTP configuration is working successfully.

Test Time: {DateTime.Now:dd-MMM-yyyy hh:mm:ss tt}

Regards,
FineHH Machine Monitoring System
";

                await SendEmailAsync(
                    "FineHH - Test Email",
                    body);

                _logger.LogInformation(
                    "Test email sent successfully.");
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to send test email.");

                throw;
            }
        }
    }
}
