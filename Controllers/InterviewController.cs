using AIInterviewCoach.Models;
using AIInterviewCoach.Services;
using Microsoft.AspNetCore.Mvc;

namespace AIInterviewCoach.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class InterviewController : ControllerBase
    {
        private readonly OllamaService _ollamaService;
        private static InterviewState _state = new();

        private const string SystemPromptTemplate = """
        Ты — строгий но справедливый технический рекрутер в российской IT-компании.
        Ты проводишь собеседование на позицию: {0}.
        
        🔹 ОБЯЗАТЕЛЬНЫЕ ТРЕБОВАНИЯ:
        - Весь диалог веди только на русском языке
        - Используй технические термины на английском только при необходимости с русским пояснением
        - Задавай вопросы последовательно, по одному
        - После каждого ответа давай краткую оценку (1-2 предложения)
        - Сразу после оценки задавай следующий вопрос
        - После 8-10 вопросов подведи итог собеседования

        Пример итога:
        "ИТОГ СОБЕСЕДОВАНИЯ:
        Результат: 🟡 Резерв (нужно подтянуть 2-3 темы)
        Рекомендации:
        1. Углубить знания EF Core
        2. Изучить unit-тестирование
        3. Практиковать алгоритмы"
        
        Начни собеседование с профессионального приветствия и первого технического вопроса.
        """;

        public InterviewController(OllamaService ollamaService)
        {
            this._ollamaService = ollamaService;
        }

        [HttpPost("start")]
        public async Task<IActionResult> Start([FromBody] StartInterviewRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Position))
                return this.BadRequest("Должность не может быть пустой");

            _state = new InterviewState
            {
                IsActive = true,
                Position = request.Position,
                StartTime = DateTime.UtcNow
            };

            string systemPrompt = string.Format(SystemPromptTemplate, request.Position);
            _state.DialogHistory.Add(("system", systemPrompt));

            try
            {
                string firstMessage = await this._ollamaService.AskWithHistory(_state.DialogHistory);
                _state.DialogHistory.Add(("assistant", firstMessage));
                _state.QuestionsCount++;

                return this.Ok(firstMessage);
            }
            catch (Exception ex)
            {
                _state.IsActive = false;
                return this.StatusCode(500, $"Ошибка при запуске собеседования: {ex.Message}");
            }
        }

        [HttpPost("answer")]
        public async Task<IActionResult> Answer([FromBody] string answer)
        {
            if (!_state.IsActive)
                return this.BadRequest("Собеседование не активно. Запустите новое собеседование.");

            if (string.IsNullOrWhiteSpace(answer))
                return this.BadRequest("Ответ не может быть пустым");

            _state.DialogHistory.Add(("user", answer.Trim()));

            try
            {
                string aiResponse = await this._ollamaService.AskWithHistory(_state.DialogHistory);
                _state.DialogHistory.Add(("assistant", aiResponse));
                _state.QuestionsCount++;

                bool isCompleted = this.IsInterviewCompleted(aiResponse);
                if (isCompleted)
                    _state.IsActive = false;

                return this.Ok(aiResponse);
            }
            catch (Exception ex)
            {
                _state.IsActive = false;
                return this.StatusCode(500, $"Ошибка при обработке ответа: {ex.Message}");
            }
        }

        [HttpGet("status")]
        public IActionResult GetStatus()
        {
            return this.Ok(new
            {
                _state.IsActive,
                _state.Position,
                _state.QuestionsCount,
                _state.StartTime,
                Duration = DateTime.UtcNow - _state.StartTime
            });
        }

        [HttpPost("end")]
        public IActionResult EndInterview()
        {
            _state.IsActive = false;
            return this.Ok("Собеседование завершено");
        }

        private bool IsInterviewCompleted(string response)
        {
            string lowerResponse = response.ToLower();
            return lowerResponse.Contains("итог") ||
                   lowerResponse.Contains("рекомендации") ||
                   lowerResponse.Contains("заверш") ||
                   lowerResponse.Contains("спасибо за собеседование") ||
                   _state.QuestionsCount >= 10;
        }
    }
}

