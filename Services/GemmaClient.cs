using System.Net.Http.Json;
using System.Text.Json;
using AgenteTucano.Models;

namespace AgenteTucano.Services;

public class GemmaClient
{
    // Lista de ferramentas no formato de developer message do FunctionGemma.
    private const string MensagemDeveloper =
        """You are a model that can do function calling with the following functions. Available tools: [{"name":"calculadora","description":"Executa operações matemáticas","parameters":{"type":"object","properties":{"expressao":{"type":"string"}},"required":["expressao"]}},{"name":"ler_arquivo","description":"Lê arquivo de texto","parameters":{"type":"object","properties":{"caminho":{"type":"string"}},"required":["caminho"]}}]""";

    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromMinutes(3) };
    private readonly AppSettings _settings;

    public GemmaClient(AppSettings settings)
    {
        _settings = settings;
    }

    /// <summary>Etapa 2: envia a intenção em inglês e recebe a chamada de ferramenta no formato &lt;start_function_call&gt;.</summary>
    public async Task<string> GerarChamada(string intencaoIngles, CancellationToken ct = default)
    {
        string url = _settings.GemmaUrl;
        var corpo = new
        {
            model = "gemma",
            messages = new[]
            {
                new { role = "developer", content = MensagemDeveloper },
                new { role = "user", content = intencaoIngles }
            },
            max_tokens = 200,
            temperature = 0.1,
            stop = new[] { "<end_function_call>" }
        };

        try
        {
            using var resposta = await Http.PostAsJsonAsync(url, corpo, ct);
            string json = await resposta.Content.ReadAsStringAsync(ct);
            if (!resposta.IsSuccessStatusCode)
                throw new HttpRequestException($"O servidor do FunctionGemma respondeu {(int)resposta.StatusCode} ({resposta.ReasonPhrase}).");

            using var doc = JsonDocument.Parse(json);
            return TucanoClient.ExtrairConteudo(doc);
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
}
