using System.Text.Json;

namespace AgenteTucano.Models;

public class AppSettings
{
    public string TucanoUrl { get; set; } = "http://127.0.0.1:8081/v1/chat/completions";
    public string GemmaUrl { get; set; } = "http://127.0.0.1:8082/v1/chat/completions";
    public string ModelsDirectory { get; set; } = @"%LOCALAPPDATA%\AgenteTucano\models";
    public string TucanoModelUrl { get; set; } = "https://huggingface.co/Polygl0t/Tucano3-0.5B-Instruct-GGUF/resolve/main/models-0.5B-Q4_K_M.gguf";
    public string GemmaModelUrl { get; set; } = "https://huggingface.co/ggml-org/functiongemma-270m-it-GGUF/resolve/main/functiongemma-270m-it-q8_0.gguf";
    public string TucanoModelFileName { get; set; } = "models-0.5B-Q4_K_M.gguf";
    public string GemmaModelFileName { get; set; } = "functiongemma-270m-it-q8_0.gguf";
    public string LlamaServerPath { get; set; } = @"%LOCALAPPDATA%\AgenteTucano\llama\llama-server.exe";
    public string LlamaServerDownloadUrl { get; set; } = "https://github.com/ggml-org/llama.cpp/releases/download/b13810/llama-b13810-bin-win-cpu-x64.zip";

    /// <summary>Erro ao ler o appsettings.json, se houver. O app continua com os valores padrão.</summary>
    public string? LoadError { get; private set; }

    /// <summary>ModelsDirectory com as variáveis de ambiente expandidas (ex.: %LOCALAPPDATA%).</summary>
    public string ModelsPath => Environment.ExpandEnvironmentVariables(ModelsDirectory);

    public static AppSettings Load()
    {
        AppSettings settings = new();
        string? arquivo = new[]
        {
            Path.Combine(AppContext.BaseDirectory, "appsettings.json"),
            Path.Combine(Environment.CurrentDirectory, "appsettings.json")
        }.FirstOrDefault(File.Exists);

        if (arquivo != null)
        {
            try
            {
                string json = File.ReadAllText(arquivo);
                settings = JsonSerializer.Deserialize<AppSettings>(json, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true,
                    ReadCommentHandling = JsonCommentHandling.Skip,
                    AllowTrailingCommas = true
                }) ?? new AppSettings();
            }
            catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
            {
                settings = new AppSettings { LoadError = ex.Message };
            }
        }

        // Valores ausentes ou vazios no JSON voltam para o padrão.
        var padrao = new AppSettings();
        settings.TucanoUrl = Fallback(settings.TucanoUrl, padrao.TucanoUrl);
        settings.GemmaUrl = Fallback(settings.GemmaUrl, padrao.GemmaUrl);
        settings.ModelsDirectory = Fallback(settings.ModelsDirectory, padrao.ModelsDirectory);
        settings.TucanoModelUrl = Fallback(settings.TucanoModelUrl, padrao.TucanoModelUrl);
        settings.GemmaModelUrl = Fallback(settings.GemmaModelUrl, padrao.GemmaModelUrl);
        settings.TucanoModelFileName = Fallback(settings.TucanoModelFileName, padrao.TucanoModelFileName);
        settings.GemmaModelFileName = Fallback(settings.GemmaModelFileName, padrao.GemmaModelFileName);
        settings.LlamaServerPath = Fallback(settings.LlamaServerPath, padrao.LlamaServerPath);
        settings.LlamaServerDownloadUrl = Fallback(settings.LlamaServerDownloadUrl, padrao.LlamaServerDownloadUrl);

        // Variáveis de ambiente sobrescrevem o arquivo.
        settings.TucanoUrl = Environment.GetEnvironmentVariable("AGENTETUCANO_TUCANO_URL") ?? settings.TucanoUrl;
        settings.GemmaUrl = Environment.GetEnvironmentVariable("AGENTETUCANO_GEMMA_URL") ?? settings.GemmaUrl;
        settings.ModelsDirectory = Environment.GetEnvironmentVariable("AGENTETUCANO_MODELS_DIRECTORY") ?? settings.ModelsDirectory;
        settings.LlamaServerPath = Environment.GetEnvironmentVariable("AGENTETUCANO_LLAMA_SERVER_PATH") ?? settings.LlamaServerPath;

        return settings;
    }

    private static string Fallback(string? valor, string padrao)
        => string.IsNullOrWhiteSpace(valor) ? padrao : valor;
}
