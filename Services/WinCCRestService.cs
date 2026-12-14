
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

            string username = _configuration["WinCC:Username"] ?? "";
            string password = _configuration["WinCC:Password"] ?? "";

            string credentials = Convert.ToBase64String(
                Encoding.UTF8.GetBytes($"{username}:{password}")
            );

            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Basic", credentials);
        }

        public async Task<double?> GetTagValueAsync(string tagName)
        {
            try
            {
                string baseUrl =
                    _configuration["WinCC:BaseUrl"]?.TrimEnd('/') ?? "";

                string url = $"{baseUrl}/tagManagement/Value/{tagName}";

                HttpResponseMessage response =
                    await _httpClient.GetAsync(url);

                response.EnsureSuccessStatusCode();

                string json = await response.Content.ReadAsStringAsync();

                using JsonDocument document = JsonDocument.Parse(json);

                string? value = document.RootElement
                    .GetProperty("value")
                    .GetString();

                if (double.TryParse(
                    value,
                    NumberStyles.Any,
                    CultureInfo.InvariantCulture,
                    out double result))
                {
                    return result;
                }

                return null;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"WinCC Tag Error ({tagName}): {ex.Message}");
                return null;
            }
        }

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
