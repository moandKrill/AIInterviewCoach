using AIInterviewCoach.Services;
using Serilog;
using System.Diagnostics;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace AIInterviewCoach
{
    public class Program
    {
        public static void Main(string[] args)
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            Console.OutputEncoding = Encoding.UTF8;

            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Information()
                .WriteTo.Console()
                .WriteTo.File("logs/log-.txt", rollingInterval: RollingInterval.Day)
                .CreateLogger();

            try
            {
                Log.Information("Starting web application");

                WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

                ConfigureServices(builder);

                WebApplication app = builder.Build();

                ConfigureMiddleware(app);

                app.Run();
            }
            catch (Exception ex)
            {
                Log.Fatal(ex, "Application terminated unexpectedly");
            }
            finally
            {
                Log.CloseAndFlush();
            }
        }

        private static void ConfigureServices(WebApplicationBuilder builder)
        {
            builder.WebHost.ConfigureKestrel(options =>
            {
                options.Limits.MaxRequestHeadersTotalSize = 65536;
            });

            // Подключаем Ollama
            builder.Services.AddHttpClient<OllamaService>(client =>
            {
                client.BaseAddress = new Uri("http://localhost:11434"); // Ollama API
            });

            // CORS
            builder.Services.AddCors(options =>
            {
                options.AddPolicy("AllowReact", policy =>
                {
                    policy.WithOrigins(
                        "http://localhost:3000",
                        "https://localhost:3000",
                        "http://localhost:3001",
                        "https://localhost:3001",
                        "https://localhost:7179",
                        "http://localhost:5147"
                    )
                    .AllowAnyHeader()
                    .AllowAnyMethod();
                });
            });

            // Контроллеры + JSON
            builder.Services.AddControllers()
                .AddJsonOptions(options =>
                {
                    options.JsonSerializerOptions.Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
                    options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
                    options.JsonSerializerOptions.WriteIndented = true;
                });

            builder.Services.AddEndpointsApiExplorer();

            // Swagger
            if (builder.Environment.IsDevelopment())
            {
                builder.Services.AddSwaggerGen(c =>
                {
                    c.SwaggerDoc("v1", new() { Title = "AI Interview Coach API", Version = "v1" });
                });
            }

            builder.Host.UseSerilog();
        }

        private static void ConfigureMiddleware(WebApplication app)
        {
            // Обработка ошибок
            app.UseExceptionHandler("/error");
            app.UseStatusCodePagesWithReExecute("/error/{0}");

            StartOllamaService();
            CreatePromptFiles();

            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
                app.UseDeveloperExceptionPage();
            }

            app.UseHttpsRedirection();
            app.UseCors("AllowReact");
            app.UseAuthorization();

            app.MapControllers();

            ConfigureSpa(app);

            app.MapGet("/error", () => Results.Problem("An error occurred", statusCode: 500));
            app.MapGet("/error/{statusCode}", (int statusCode) =>
                Results.Problem($"Error with status code: {statusCode}", statusCode: statusCode));
        }

        private static void StartOllamaService()
        {
            try
            {
                if (Process.GetProcessesByName("ollama").Length == 0)
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = "ollama",
                        Arguments = "serve",
                        UseShellExecute = true,
                        CreateNoWindow = true
                    });
                    Log.Information("Ollama service started");
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to start Ollama service");
            }
        }

        private static void CreatePromptFiles()
        {
            try
            {
                if (!Directory.Exists("Prompts"))
                {
                    Directory.CreateDirectory("Prompts");

                    Dictionary<string, string> prompts = new Dictionary<string, string>
                    {
                        { "csharp_interview.txt", "Ты — технический рекрутер C#. Оцени ответ кандидата строго, но конструктивно." },
                        { "sql_questions.txt", "Ты — senior SQL-разработчик. Проверь знание SQL у кандидата." },
                        { "system_design.md", "# Оценка системного дизайна\n## Вопрос: {question}\n## Ответ: {answer}" }
                    };

                    foreach (KeyValuePair<string, string> prompt in prompts)
                    {
                        if (!File.Exists($"Prompts/{prompt.Key}"))
                        {
                            File.WriteAllText($"Prompts/{prompt.Key}", prompt.Value, Encoding.UTF8);
                        }
                    }

                    Log.Information("Prompt files created successfully");
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to create prompt files");
            }
        }

        private static void ConfigureSpa(WebApplication app)
        {
            app.UseDefaultFiles();
            app.UseStaticFiles();
            app.MapFallbackToFile("index.html");
        }
    }
}
