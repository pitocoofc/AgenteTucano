using System.Net.Http.Json;
using System.Text.Json;
using AgenteTucano.Models;

namespace AgenteTucano.Services;

public class TucanoClient
{
    private const string PromptIntencao =
        "You are an intent translator. The user speaks Portuguese. Translate the user request into a short clear English sentence. Output ONLY the English sentence.";

    private const string PromptResposta =
        "Você é um assistente em português. Responda de forma natural usando o resultado da ferramenta.";

    // Timeout alto porque modelos em CPU/GPU fraca podem demorar varios minutos.
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromMinutes(10) };
    private readonly AppSettings _settings;

    public TucanoClient(AppSettings settings)
    {
        _settings = settings;
    }

    /// <summary>Etapa 1: traduz a pergunta em português para uma intenção curta em inglês.</summary>
    public Task<string> EnviarIntencao(string pergunta, CancellationToken ct = default)
        => EnviarAsync(PromptIntencao, pergunta, maxTokens: 80, temperatura: 0.1, ct);

    /// <summary>Etapa 4: monta a resposta final em português usando o resultado da ferramenta.</summary>
    public Task<string> EnviarRespostaFinal(string pergunta, string resultado, CancellationToken ct = default)
        => EnviarAsync(PromptResposta, "Pergunta: " + pergunta + "\nResultado: " + resultado, maxTokens: 200, temperatura: 0.3, ct);

    private async Task<string> EnviarAsync(string systemPrompt, string userContent, int maxTokens, double temperatura, CancellationToken ct)
    {
        string url = _settings.TucanoUrl;
        var corpo = new
        {
            model = "tucano",
            messages = new[]
            {
                new { role = "system", content = systemPrompt },
                new { role = "user", content = userContent }
            },
            max_tokens = maxTokens,
            temperature = temperatura
        };

        try
        {
            using var resposta = await Http.PostAsJsonAsync(url, corpo, ct);
            string json = await resposta.Content.ReadAsStringAsync(ct);
            if (!resposta.IsSuccessStatusCode)
                throw new HttpRequestException($"O servidor do Tucano respondeu {(int)resposta.StatusCode} ({resposta.ReasonPhrase}).");

            using var doc = JsonDocument.Parse(json);
            return ExtrairConteudo(doc).Trim();
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new TaskCanceledException("Timeout na requisição");
        }
        catch (JsonException)
        {
            throw new JsonException("Resposta inválida do servidor");
        }
        catch (HttpRequestException ex)
        {
            throw new HttpRequestException($"Servidor não respondeu. Verifique se o llama-server está rodando em {url}", ex);
        }
    }

    internal static string ExtrairConteudo(JsonDocument doc)
    {
        if (!doc.RootElement.TryGetProperty("choices", out var choices) ||
            choices.ValueKind != JsonValueKind.Array ||
            choices.GetArrayLength() == 0)
        {
            throw new JsonException("Resposta inválida do servidor");
        }

        if (!choices[0].TryGetProperty("message", out var message) ||
            !message.TryGetProperty("content", out var content))
        {
            throw new JsonException("Resposta inválida do servidor");
        }

        return content.ValueKind == JsonValueKind.String ? content.GetString() ?? "" : "";
    }
}
