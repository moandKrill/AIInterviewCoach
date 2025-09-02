using System.Text;
using System.Text.Json;

namespace AIInterviewCoach.Services
{
    public class OllamaService
    {
        private readonly HttpClient _httpClient;
        private const string Model = "llama3:latest";
        private readonly string _promptsPath = Path.Combine(Directory.GetCurrentDirectory(), "Prompts");

        public OllamaService(HttpClient httpClient)
        {
            this._httpClient = httpClient;
            if (this._httpClient.BaseAddress == null)
                this._httpClient.BaseAddress = new Uri("http://localhost:11434");
        }

        /// <summary>
        /// Загружает промпт из папки Prompts.
        /// </summary>
        private string LoadPrompt(string fileName, string fallback = "")
        {
            try
            {
                string path = Path.Combine(this._promptsPath, fileName);

                if (!File.Exists(path))
                {
                    return string.IsNullOrEmpty(fallback)
                        ? "Ты — технический рекрутер. Задавай вопросы и оценивай ответы кандидата."
                        : fallback;
                }

                return File.ReadAllText(path, Encoding.UTF8);
            }
            catch
            {
                return fallback;
            }
        }

        // Одноразовый prompt (без истории) — /api/generate
        public async Task<string> AskOllama(string promptOrFile, bool isFile = false)
        {
            string prompt = isFile ? this.LoadPrompt(promptOrFile) : promptOrFile;

            var request = new { model = Model, prompt, stream = false };
            HttpResponseMessage response = await this._httpClient.PostAsJsonAsync("/api/generate", request);
            response.EnsureSuccessStatusCode();

            string json = await response.Content.ReadAsStringAsync();
            using JsonDocument doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("response", out JsonElement r))
                return r.GetString() ?? "";

            // fallback, если JSONL
            StringBuilder sb = new StringBuilder();
            foreach (string line in json.Split('\n'))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                using JsonDocument ldoc = JsonDocument.Parse(line);
                if (ldoc.RootElement.TryGetProperty("response", out JsonElement rs))
                    sb.Append(rs.GetString());
            }
            return sb.ToString();
        }

        // Чат с историей — /api/chat
        public async Task<string> AskWithHistory(List<(string Role, string Content)> history, string? userMessage = null, string? systemPromptFile = null)
        {
            List<object> messages = new List<object>();

            // если есть системный промпт
            if (!string.IsNullOrEmpty(systemPromptFile))
            {
                string sysPrompt = this.LoadPrompt(systemPromptFile);
                messages.Add(new { role = "system", content = sysPrompt });
            }

            messages.AddRange(history.Select(h => new { role = h.Role, content = h.Content }));

            if (!string.IsNullOrWhiteSpace(userMessage))
                messages.Add(new { role = "user", content = userMessage! });

            var request = new { model = Model, messages, stream = false };
            HttpResponseMessage response = await this._httpClient.PostAsJsonAsync("/api/chat", request);
            response.EnsureSuccessStatusCode();

            string json = await response.Content.ReadAsStringAsync();
            using JsonDocument doc = JsonDocument.Parse(json);
            return doc.RootElement
                      .GetProperty("message")
                      .GetProperty("content")
                      .GetString() ?? "";
        }

        // Обёртка под фидбек по Q/A (можно указать свой промпт)
        public Task<string> GetFeedbackAsync(string question, string answer, string? promptFile = null)
        {
            string basePrompt = string.IsNullOrEmpty(promptFile)
                ? "Ты — технический рекрутер C#. Оцени ответ кандидата строго, но конструктивно."
                : this.LoadPrompt(promptFile);

            string prompt = $"{basePrompt}\n\nВопрос:\n{question}\n\nОтвет кандидата:\n{answer}\n\nФидбек:";
            return this.AskOllama(prompt);
        }
    }
}
