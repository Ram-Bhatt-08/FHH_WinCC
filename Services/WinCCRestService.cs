
using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using FHH_Demo_WinCC.Models;

namespace FHH_Demo_WinCC.Services
{
    public class WinCCRestService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;

        public WinCCRestService(
            HttpClient httpClient,
            IConfiguration configuration)
        {
            _httpClient = httpClient;
            _configuration = configuration;

            string username =
                _configuration["WinCC:Username"] ?? "";

            string password =
                _configuration["WinCC:Password"] ?? "";

            if (!string.IsNullOrWhiteSpace(username) ||
                !string.IsNullOrWhiteSpace(password))
            {
                string credentials =
                    Convert.ToBase64String(
                        Encoding.UTF8.GetBytes(
                            $"{username}:{password}"
                        )
                    );

                _httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue(
                        "Basic",
                        credentials
                    );
            }
        }

        // Read a single WinCC tag value
        public async Task<double?> GetTagValueAsync(string tagName)
        {
            try
            {
                string baseUrl =
                    _configuration["WinCC:BaseUrl"]?.TrimEnd('/') ?? "";

                // Validate WinCC Base URL
                if (string.IsNullOrWhiteSpace(baseUrl))
                {
                    Console.WriteLine(
                        "WinCC Error: BaseUrl is missing in configuration."
                    );

                    return null;
                }

                // Validate absolute URL
                if (!Uri.TryCreate(
                    baseUrl,
                    UriKind.Absolute,
                    out Uri? baseUri))
                {
                    Console.WriteLine(
                        "WinCC Error: Invalid BaseUrl configuration."
                    );

                    return null;
                }

                string url =
                    $"{baseUri.AbsoluteUri.TrimEnd('/')}" +
                    $"/tagManagement/Value/{Uri.EscapeDataString(tagName)}";

                HttpResponseMessage response =
                    await _httpClient.GetAsync(url);

                response.EnsureSuccessStatusCode();

                string json =
                    await response.Content.ReadAsStringAsync();

                using JsonDocument document =
                    JsonDocument.Parse(json);

                if (!document.RootElement.TryGetProperty(
                    "value",
                    out JsonElement valueElement))
                {
                    Console.WriteLine(
                        $"WinCC Error: Value property missing for {tagName}"
                    );

                    return null;
                }

                string? value = valueElement.ValueKind switch
                {
                    JsonValueKind.String =>
                        valueElement.GetString(),

                    JsonValueKind.Number =>
                        valueElement.GetRawText(),

                    _ => null
                };

                if (double.TryParse(
                    value,
                    NumberStyles.Any,
                    CultureInfo.InvariantCulture,
                    out double result))
                {
                    return result;
                }

                Console.WriteLine(
                    $"WinCC Error: Invalid value received for {tagName}"
                );

                return null;
            }
            catch (Exception ex)
            {
                Console.WriteLine(
                    $"WinCC Tag Error ({tagName}): {ex.Message}"
                );

                return null;
            }
        }

        // Read all machine data
        public async Task<MachineLiveData> GetMachineDataAsync()
        {
            var machine = new MachineLiveData
            {
                MachineName = "Machine_01",
                RecordedAt = DateTime.Now
            };

            machine.Temperature =
                await GetTagValueAsync("M01_Temperature") ?? 0;

            machine.Pressure =
                await GetTagValueAsync("M01_Pressure") ?? 0;

            machine.MotorRPM =
                (int)(await GetTagValueAsync("M01_MotorRPM") ?? 0);

            machine.Vibration =
                await GetTagValueAsync("M01_Vibration") ?? 0;

            machine.ProductionCount =
                (int)(await GetTagValueAsync("M01_ProductionCount") ?? 0);

            machine.RejectedProducts =
                (int)(await GetTagValueAsync("M01_RejectedProducts") ?? 0);

            machine.MachineSpeed =
                await GetTagValueAsync("M01_MachineSpeed") ?? 0;

            machine.MachineStatus =
                (int)(await GetTagValueAsync("M01_MachineStatus") ?? 0);

            machine.HighTemperatureAlarm =
                (await GetTagValueAsync("M01_HighTemperatureAlarm") ?? 0) == 1;

            machine.LowPressureAlarm =
                (await GetTagValueAsync("M01_LowPressureAlarm") ?? 0) == 1;

            return machine;
        }
    }
}
