using System.Net.Http.Json;
using System.Text.Json;
using AgenteTucano.Models;

namespace AgenteTucano.Services;

public class GemmaClient
{
    // O template do FunctionGemma (com --jinja) formata o campo "tools" como declaracoes:
    // <start_function_declaration>declaration:calculadora{...}<end_function_declaration>.
    // Enviar a lista de ferramentas como JSON na developer message gera saída quebrada.
    private const string MensagemDeveloper =
        "You are a model that can do function calling with the following functions";

    private static readonly object[] Ferramentas =
    {
        new
        {
            type = "function",
            function = new
            {
                name = "calculadora",
                description = "Executa operações matemáticas",
                parameters = new
                {
                    type = "object",
                    properties = new { expressao = new { type = "string" } },
                    required = new[] { "expressao" }
                }
            }
        },
        new
        {
            type = "function",
            function = new
            {
                name = "ler_arquivo",
                description = "Lê arquivo de texto",
                parameters = new
                {
                    type = "object",
                    properties = new { caminho = new { type = "string" } },
                    required = new[] { "caminho" }
                }
            }
        }
    };

    // Timeout alto porque modelos grandes em CPU/GPU fraca podem demorar varios minutos.
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromMinutes(10) };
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
            tools = Ferramentas,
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
