using AIInterviewCoach.Models;
using System.Text.Json;

namespace AIInterviewCoach.Services
{
    public class PromptProvider
    {
        private readonly string _basePath;

        public PromptProvider(string basePath = "Prompts")
        {
            this._basePath = basePath;
        }

        public InterviewPrompt LoadPrompt(string stack, string level)
        {
            string path = Path.Combine(this._basePath, stack.ToLower(), $"{level.ToLower()}.json");

            if (!File.Exists(path))
                throw new FileNotFoundException($"Файл промпта не найден: {path}");

            string json = File.ReadAllText(path);
            InterviewPrompt? prompt = JsonSerializer.Deserialize<InterviewPrompt>(json);

            if (prompt == null)
                throw new Exception($"Не удалось десериализовать промпт: {path}");

            // Подставляем плейсхолдеры
            prompt.SystemPrompt = prompt.SystemPrompt
                .Replace("{stack}", prompt.Stack)
                .Replace("{role}", prompt.Role)
                .Replace("{level}", prompt.Level);

            return prompt;
        }
    }
}
