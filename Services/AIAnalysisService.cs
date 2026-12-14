
using FHH_Demo_WinCC.Data;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace FHH_Demo_WinCC.Services
{
    public class AIAnalysisService
    {
        private readonly ApplicationDbContext _context;
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;
        private readonly ILogger<AIAnalysisService> _logger;

        public AIAnalysisService(
            ApplicationDbContext context,
            HttpClient httpClient,
            IConfiguration configuration,
            ILogger<AIAnalysisService> logger)
        {
            _context = context;
            _httpClient = httpClient;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<string> AnswerQuestionAsync(
            string question,
            List<ChatTurn>? history = null)
        {
            try
            {
                // 1. Validate question
                if (string.IsNullOrWhiteSpace(question))
                {
                    return "Please enter a question.";
                }

                // 2. Get latest machine readings from SQL Server
                var readings = await _context.MachineReadings
                    .AsNoTracking()
                    .OrderByDescending(x => x.RecordedAt)
                    .Take(50)
                    .Select(x => new
                    {
                        x.MachineName,
                        x.Temperature,
                        x.Pressure,
                        x.MotorRPM,
                        x.Vibration,
                        x.ProductionCount,
                        x.RejectedProducts,
                        x.MachineSpeed,
                        x.MachineStatus,
                        x.HighTemperatureAlarm,
                        x.LowPressureAlarm,
                        x.RecordedAt
                    })
                    .ToListAsync();

                // 3. Get latest LIR reports from SQL Server
                // PDF bytes are intentionally excluded.
                var lirReports = await _context.LIRReports
                    .AsNoTracking()
                    .OrderByDescending(x => x.GeneratedAt)
                    .Take(20)
                    .Select(x => new
                    {
                        x.ReportNumber,
                        x.MachineName,
                        x.MachineStopDateTime,
                        x.Temperature,
                        x.Pressure,
                        x.MotorRPM,
                        x.Vibration,
                        x.ProductionCount,
                        x.RejectedProducts,
                        x.MachineSpeed,
                        x.MachineStatus,
                        x.AlarmDetails,
                        x.GeneratedAt,
                        x.EmailSent
                    })
                    .ToListAsync();

                // 4. Check available database information
                if (readings.Count == 0 && lirReports.Count == 0)
                {
                    return "No machine readings or LIR reports are available in the database yet. Please check whether WinCC data collection and LIR report generation are working.";
                }

                _logger.LogInformation(
                    "Retrieved {ReadingCount} machine readings and {ReportCount} LIR reports.",
                    readings.Count,
                    lirReports.Count);

                // 5. Serialize machine readings
                string machineData = JsonSerializer.Serialize(readings);

                // 6. Serialize LIR report details
                string lirReportData = JsonSerializer.Serialize(lirReports);

                // 7. Read DeepSeek configuration
                string endpoint =
                    _configuration["DeepSeek:Endpoint"]
                    ?? throw new InvalidOperationException(
                        "DeepSeek endpoint is missing.");

                string apiKey =
                    _configuration["DeepSeek:ApiKey"]
                    ?? throw new InvalidOperationException(
                        "DeepSeek API key is missing.");

                string model =
                    _configuration["DeepSeek:DeploymentModel"]
                    ?? throw new InvalidOperationException(
                        "DeepSeek deployment name is missing.");

                string url =
                    $"{endpoint.TrimEnd('/')}/openai/v1/chat/completions";

                // 8. Prepare AI system instructions
                string systemPrompt = $@"
You are FineHH AI, an intelligent industrial machine monitoring and troubleshooting assistant.

You help maintenance teams and administrators understand machine failures, analyse incident reports and identify possible reasons for machine problems.

YOUR RESPONSIBILITIES:

1. Machine Monitoring
   - Identify running and stopped machines.
   - Analyse temperature, pressure, vibration and motor RPM.
   - Identify unusual machine readings.
   - Check active machine alarms.

2. Performance Analysis
   - Analyse production count and rejected products.
   - Compare machine performance.
   - Identify unusual production patterns.
   - Use historical readings when answering performance questions.

3. LIR Report Analysis
   - Analyse the available Loss Incident Reports (LIR).
   - Examine the machine readings recorded when the machine stopped.
   - Analyse temperature, pressure, vibration, motor RPM and machine speed.
   - Examine alarm details recorded in the report.
   - Identify repeated incidents involving the same machine.
   - Compare previous incidents with recent machine readings.
   - Identify patterns that may indicate recurring problems.
   - Refer to ReportNumber when discussing a particular LIR report.
   - Explain the information recorded in an incident report.

4. Troubleshooting and Root Cause Analysis
   - Help users understand why a machine may have stopped.
   - Identify abnormal readings before or around a machine stop.
   - Compare current readings with historical readings.
   - Examine available LIR reports for repeated failure patterns.
   - Suggest possible technical reasons for a machine problem.
   - Provide practical inspection and troubleshooting steps.
   - Recommend which machine components or conditions should be checked.
   - Prioritise safety when a machine is stopped or showing critical readings.

5. User Questions
   - Answer in simple and understandable language.
   - Maintain context from previous messages.
   - Give direct and useful answers.
   - Explain technical terms when necessary.

IMPORTANT TROUBLESHOOTING RULES:

- Use only the supplied machine readings and LIR report details for factual information.
- Never invent machine names, readings, alarms, report numbers or historical events.
- Do not assume that an alarm is the confirmed root cause of a failure.
- Clearly distinguish:
  a. Observed facts from database records.
  b. Possible causes based on those observations.
  c. Recommended inspection steps.
- Do not present a possible root cause as a confirmed cause.
- If the available information is insufficient, clearly explain what additional information is needed.
- If a user asks about a particular LIR report, use its ReportNumber to identify it.
- If the requested report is not in the supplied data, explain that it is not available in the current report dataset.
- Do not claim to have analysed the original PDF file. You are analysing structured LIR report information stored in the database.
- Only the latest 50 machine readings and latest 20 LIR reports are supplied.
- Do not assume fixed safe operating limits unless they are provided in the data.
- Use RecordedAt for machine reading timestamps.
- Use MachineStopDateTime for incident timestamps.
- Use GeneratedAt for report generation timestamps.

MACHINE STATUS DEFINITIONS:

- MachineStatus = 1 means Running.
- MachineStatus = 0 means Stopped.
- HighTemperatureAlarm = true means the alarm is active.
- LowPressureAlarm = true means the alarm is active.

HOW TO ANSWER TROUBLESHOOTING QUESTIONS:

When a user asks why a machine stopped or why an error occurred, structure the response as follows when relevant:

1. Problem Summary
   Explain the machine issue.

2. Observed Data
   Mention actual readings, timestamps and alarm details from the database.

3. LIR Report Findings
   Mention relevant report numbers and incident details.

4. Possible Causes
   Explain likely causes based on the available evidence.
   Rank them by how strongly the data supports them, without claiming certainty.

5. Recommended Troubleshooting
   Give practical steps for the maintenance team to inspect.

6. Conclusion
   Summarise what should be investigated first.

Avoid unnecessary sections for simple questions.

CURRENT DATE AND TIME:
{DateTime.Now:dd-MMM-yyyy hh:mm:ss}

AVAILABLE MACHINE READINGS:
{machineData}

AVAILABLE LIR INCIDENT REPORTS:
{lirReportData}
";

                // 9. Prepare conversation messages
                var messages = new List<object>
                {
                    new
                    {
                        role = "system",
                        content = systemPrompt
                    }
                };

                // 10. Add previous conversation history
                if (history != null)
                {
                    foreach (var turn in history.TakeLast(10))
                    {
                        if ((turn.Role == "user" ||
                             turn.Role == "assistant") &&
                            !string.IsNullOrWhiteSpace(turn.Content))
                        {
                            messages.Add(new
                            {
                                role = turn.Role,
                                content = turn.Content
                            });
                        }
                    }
                }

                // 11. Add current user question
                messages.Add(new
                {
                    role = "user",
                    content = question
                });

                // 12. Prepare API request
                var requestBody = new
                {
                    model = model,
                    messages = messages,
                    temperature = 0.3
                };

                // 13. Call DeepSeek with retry handling
                string responseBody = string.Empty;
                bool requestSucceeded = false;

                const int maxAttempts = 3;

                for (int attempt = 1; attempt <= maxAttempts; attempt++)
                {
                    using var request = new HttpRequestMessage(
                        HttpMethod.Post,
                        url);

                    request.Headers.Add("api-key", apiKey);
                    request.Content = JsonContent.Create(requestBody);

                    using var response =
                        await _httpClient.SendAsync(request);

                    responseBody =
                        await response.Content.ReadAsStringAsync();

                    if (response.IsSuccessStatusCode)
                    {
                        requestSucceeded = true;
                        break;
                    }

                    _logger.LogWarning(
                        "DeepSeek API request failed. Status: {StatusCode}, Attempt: {Attempt}",
                        (int)response.StatusCode,
                        attempt);

                    // Retry only for rate limiting
                    if (response.StatusCode != HttpStatusCode.TooManyRequests)
                    {
                        break;
                    }

                    if (attempt == maxAttempts)
                    {
                        break;
                    }

                    // Calculate retry delay
                    int delayMilliseconds = 3000;

                    if (response.Headers.TryGetValues(
                        "retry-after-ms", out var retryValues))
                    {
                        string? retryValue =
                            retryValues.FirstOrDefault();

                        if (int.TryParse(
                            retryValue, out int retryDelay))
                        {
                            delayMilliseconds = retryDelay;
                        }
                    }
                    else if (response.Headers.RetryAfter?.Delta != null)
                    {
                        delayMilliseconds = (int)
                            response.Headers.RetryAfter.Delta.Value
                                .TotalMilliseconds;
                    }
                    else if (response.Headers.RetryAfter?.Date != null)
                    {
                        delayMilliseconds = (int)Math.Max(
                            0,
                            (response.Headers.RetryAfter.Date.Value -
                             DateTimeOffset.UtcNow).TotalMilliseconds);
                    }
                    else
                    {
                        delayMilliseconds = attempt * 3000;
                    }

                    // Avoid excessively long automatic waits
                    delayMilliseconds = Math.Clamp(
                        delayMilliseconds, 1000, 30000);

                    // Add a small random delay
                    delayMilliseconds +=
                        Random.Shared.Next(500, 1500);

                    _logger.LogInformation(
                        "Rate limit reached. Retrying after {Delay} milliseconds. Attempt: {Attempt}",
                        delayMilliseconds,
                        attempt);

                    await Task.Delay(delayMilliseconds);
                }

                // 14. Check final API response
                if (!requestSucceeded)
                {
                    _logger.LogError(
                        "DeepSeek API failed after retry attempts. Response: {Response}",
                        responseBody);

                    return "The AI service is temporarily busy or its rate limit has been reached. Please wait a little and try again.";
                }

                // 15. Extract AI response
                using var json = JsonDocument.Parse(responseBody);

                if (!json.RootElement.TryGetProperty(
                    "choices", out var choices) ||
                    choices.GetArrayLength() == 0)
                {
                    _logger.LogWarning(
                        "DeepSeek returned an unexpected response.");

                    return "The AI service returned an unexpected response.";
                }

                var message = choices[0].GetProperty("message");

                if (!message.TryGetProperty(
                    "content", out var content))
                {
                    return "The AI service did not return an answer.";
                }
                 
                string? answer = content.GetString();

                if (string.IsNullOrWhiteSpace(answer))
                {
                    return "The AI model returned an empty response.";
                }

                _logger.LogInformation(
                    "AI successfully analysed machine readings and LIR reports and answered the user question.");

                return answer;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error while processing AI question.");

                throw;
            }
        }
    }

    // Chat conversation model
    public class ChatTurn
    {
        public string Role { get; set; } = string.Empty;

        public string Content { get; set; } = string.Empty;
    }
}
