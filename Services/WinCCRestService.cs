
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
        private readonly ILogger<WinCCRestService> _logger;
        private readonly string _baseUrl;

        public WinCCRestService(
            HttpClient httpClient,
            IConfiguration configuration,
            ILogger<WinCCRestService> logger)
        {
            _httpClient = httpClient;
            _configuration = configuration;
            _logger = logger;

            // Read and validate WinCC BaseUrl
            string configuredUrl =
                _configuration["WinCC:BaseUrl"] ?? "";

            if (!Uri.TryCreate(
                configuredUrl,
                UriKind.Absolute,
                out Uri? baseUri) ||
                (baseUri.Scheme != Uri.UriSchemeHttp &&
                 baseUri.Scheme != Uri.UriSchemeHttps))
            {
                throw new InvalidOperationException(
                    "Invalid or missing WinCC:BaseUrl configuration.");
            }

            _baseUrl = baseUri.AbsoluteUri.TrimEnd('/');

            // Configure Basic Authentication only
            // when both username and password are provided.
            string username =
                _configuration["WinCC:Username"] ?? "";

            string password =
                _configuration["WinCC:Password"] ?? "";

            if (!string.IsNullOrWhiteSpace(username) &&
                !string.IsNullOrWhiteSpace(password))
            {
                string credentials =
                    Convert.ToBase64String(
                        Encoding.UTF8.GetBytes(
                            $"{username}:{password}"));

                _httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue(
                        "Basic",
                        credentials);
            }
        }

        // Read a single WinCC tag value
        public async Task<double?> GetTagValueAsync(string tagName)
        {
            if (string.IsNullOrWhiteSpace(tagName))
            {
                _logger.LogWarning(
                    "WinCC tag name cannot be empty.");

                return null;
            }

            try
            {
                string url =
                    $"{_baseUrl}/tagManagement/Value/" +
                    Uri.EscapeDataString(tagName);

                using HttpResponseMessage response =
                    await _httpClient.GetAsync(url);

                if (!response.IsSuccessStatusCode)
                {
                    string error =
                        await response.Content.ReadAsStringAsync();

                    _logger.LogError(
                        "WinCC API error for tag {TagName}. " +
                        "Status: {StatusCode}. Response: {Response}",
                        tagName,
                        (int)response.StatusCode,
                        error);

                    return null;
                }

                string json =
                    await response.Content.ReadAsStringAsync();

                using JsonDocument document =
                    JsonDocument.Parse(json);

                if (!document.RootElement.TryGetProperty(
                    "value",
                    out JsonElement valueElement))
                {
                    _logger.LogWarning(
                        "Value property missing for WinCC tag {TagName}.",
                        tagName);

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

                _logger.LogWarning(
                    "Invalid value received for WinCC tag {TagName}.",
                    tagName);

                return null;
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(
                    ex,
                    "WinCC connection error for tag {TagName}.",
                    tagName);

                return null;
            }
            catch (JsonException ex)
            {
                _logger.LogError(
                    ex,
                    "Invalid JSON received for tag {TagName}.",
                    tagName);

                return null;
            }
            catch (TaskCanceledException ex)
            {
                _logger.LogError(
                    ex,
                    "WinCC request timed out for tag {TagName}.",
                    tagName);

                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Unexpected error reading WinCC tag {TagName}.",
                    tagName);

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
                (await GetTagValueAsync(
                    "M01_HighTemperatureAlarm") ?? 0) == 1;

            machine.LowPressureAlarm =
                (await GetTagValueAsync(
                    "M01_LowPressureAlarm") ?? 0) == 1;

            return machine;
        }
    }
}
