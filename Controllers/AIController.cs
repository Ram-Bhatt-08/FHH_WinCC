
using FHH_Demo_WinCC.Services;
using Microsoft.AspNetCore.Mvc;

namespace FHH_Demo_WinCC.Controllers
{
    public class AIController : Controller
    {
        private readonly AIAnalysisService _aiAnalysisService;
        private readonly ILogger<AIController> _logger;

        public AIController(
            AIAnalysisService aiAnalysisService,
            ILogger<AIController> logger)
        {
            _aiAnalysisService = aiAnalysisService;
            _logger = logger;
        }

        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Chat(
            [FromBody] ChatRequest request)
        {
            if (request == null ||
                string.IsNullOrWhiteSpace(request.Message))
            {
                return BadRequest(new
                {
                    answer = "Please enter a question."
                });
            }

            try
            {
                var answer = await _aiAnalysisService.AnswerQuestionAsync(
                    request.Message,
                    request.History);

                return Json(new { answer });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "AI Chat error.");

                return StatusCode(500, new 
                {
                    answer = "Unable to process your question. Please check the database and DeepSeek API configuration."
                });
            }
        }
    }

    public class ChatRequest

    {
        public string Message { get; set; } = string.Empty;

        public List<ChatTurn> History { get; set; } = new();
    }
}
