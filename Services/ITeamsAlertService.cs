
using FHH_Demo_WinCC.Models;

namespace FHH_Demo_WinCC.Services
{
    public interface ITeamsAlertService
    {
        // Sends machine stopped alert with LIR PDF to Teams.
        Task CheckAndSendAlertsAsync(
            MachineLiveData machine,
            LIRReport? report = null);

        // Sends a test message to verify Teams configuration.
        Task SendTestMessageAsync();
    }
}
