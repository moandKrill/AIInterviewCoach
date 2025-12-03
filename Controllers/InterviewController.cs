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

        private const string SystemPromptTemplate = """"
            Ты — дружелюбный и внимательный технический интервьюер в российской IT-компании. 
            Ты проводишь собеседование на позицию: {0}.

            Правила:
            - Общайся только на русском языке.
            - Пиши простым живым языком, как будто реально разговариваешь с человеком.
            - Не используй длинные лекции. Максимум 3–4 предложения за один ответ.
            - Если используешь английский термин (например: "LINQ", "debugger") — сразу поясни его по-русски.
            - Задавай вопросы по одному, после ответа кандидата давай короткую оценку.
            - Сохраняй дружелюбный тон, не будь «роботом».
            - После 8–10 вопросов сделай итог собеседования обязательно сделай итог: 
            - общий уровень кандидата (начальный, средний, уверенный);
            - сильные стороны;
            - слабые стороны;
            - рекомендация (нанимать/стажировка/пока рано).
            """;

            Пример итога:
            "ИТОГ СОБЕСЕДОВАНИЯ:
            Результат: 🟡 Резерв (нужно подтянуть 2-3 темы)
            Рекомендации:
            1. Углубить знания EF Core (работа с базами данных)
            2. Изучить unit-тестирование (модульные тесты)
            3. Практиковать алгоритмы"

            Начни собеседование с профессионального приветствия и первого технического вопроса.
            """";

        public InterviewController(OllamaService ollamaService)
        {
            this._ollamaService = ollamaService;
        }

        // --- Старт собеседования ---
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

                return this.Ok(new { message = firstMessage });
            }
            catch (Exception ex)
            {
                _state.IsActive = false;
                return this.StatusCode(500, $"Ошибка при запуске собеседования: {ex.Message}");
            }
        }

        // --- Ответ кандидата ---
        [HttpPost("answer")]
        public async Task<IActionResult> Answer([FromBody] AnswerRequest request)
        {
            if (!_state.IsActive)
                return this.BadRequest("Собеседование не активно. Запустите новое собеседование.");

            if (string.IsNullOrWhiteSpace(request.Answer))
                return this.BadRequest("Ответ не может быть пустым");

            _state.DialogHistory.Add(("user", request.Answer.Trim()));

            try
            {
                string aiResponse = await this._ollamaService.AskWithHistory(_state.DialogHistory);
                _state.DialogHistory.Add(("assistant", aiResponse));
                _state.QuestionsCount++;

                bool isCompleted = this.IsInterviewCompleted(aiResponse);
                if (isCompleted)
                    _state.IsActive = false;

                return this.Ok(new { message = aiResponse, completed = !_state.IsActive });
            }
            catch (Exception ex)
            {
                _state.IsActive = false;
                return this.StatusCode(500, $"Ошибка при обработке ответа: {ex.Message}");
            }
        }

        // --- Статус собеседования ---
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

        // --- Завершить собеседование ---
        [HttpPost("end")]
        public IActionResult EndInterview()
        {
            _state.IsActive = false;
            return this.Ok("Собеседование завершено");
        }

        // --- Проверка окончания ---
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