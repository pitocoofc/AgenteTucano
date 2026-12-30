using System.Data;
using System.Globalization;
using System.Text.RegularExpressions;

namespace AgenteTucano.Services;

public static class ToolExecutor
{
    private const int LimiteCaracteresArquivo = 2000;

    // Formato esperado: <start_function_call>call:NOME{param:<escape>valor<escape>}<end_function_call>
    private static readonly Regex RegexChamada = new(
        @"<start_function_call>call:(\w+)\{(.*?)\}<end_function_call>",
        RegexOptions.Singleline | RegexOptions.Compiled);

    // Fallback: o servidor corta a resposta no stop "<end_function_call>", então a chamada chega sem o token final.
    private static readonly Regex RegexChamadaSemFim = new(
        @"<start_function_call>\s*call:(\w+)\{(.*)\}",
        RegexOptions.Singleline | RegexOptions.Compiled);

    private static readonly Regex RegexParametro = new(
        @"(\w+):<escape>(.*?)<escape>",
        RegexOptions.Singleline | RegexOptions.Compiled);

    private static readonly Regex RegexExpressaoValida = new(
        @"^[0-9+\-*/().\s]+$",
        RegexOptions.Compiled);

    /// <summary>Interpreta a resposta do FunctionGemma e executa a ferramenta. Nunca lança exceção.</summary>
    public static string ParseEExecutar(string respostaGemma)
    {
        string bruta = respostaGemma ?? "";

        Match chamada = RegexChamada.Match(bruta);
        if (!chamada.Success)
            chamada = RegexChamadaSemFim.Match(bruta);

        if (!chamada.Success)
            return "PARSE_ERROR: " + bruta;

        string nome = chamada.Groups[1].Value;
        string corpo = chamada.Groups[2].Value;

        var parametros = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (Match p in RegexParametro.Matches(corpo))
            parametros[p.Groups[1].Value] = p.Groups[2].Value;

        try
        {
            return nome.ToLowerInvariant() switch
            {
                "calculadora" => ExecutarCalculadora(parametros),
                "ler_arquivo" => ExecutarLerArquivo(parametros),
                _ => "PARSE_ERROR: " + bruta
            };
        }
        catch (Exception ex)
        {
            return "Erro ao executar " + nome + ": " + ex.Message;
        }
    }

    private static string ExecutarCalculadora(Dictionary<string, string> parametros)
    {
        if (!parametros.TryGetValue("expressao", out string? expressao) || string.IsNullOrWhiteSpace(expressao))
            return "Erro: parâmetro 'expressao' não informado.";

        expressao = expressao.Trim();
        if (!RegexExpressaoValida.IsMatch(expressao))
            return "Erro: expressão inválida. Use apenas números e os operadores + - * / ( ).";

        // DataTable.Compute usa a cultura corrente para ler números; fixa a cultura invariante durante o cálculo.
        CultureInfo culturaOriginal = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            object? valor = new DataTable().Compute(expressao, "");
            return Convert.ToString(valor, CultureInfo.InvariantCulture) ?? "";
        }
        finally
        {
            CultureInfo.CurrentCulture = culturaOriginal;
        }
    }

    private static string ExecutarLerArquivo(Dictionary<string, string> parametros)
    {
        if (!parametros.TryGetValue("caminho", out string? caminho) || string.IsNullOrWhiteSpace(caminho))
            return "Erro: parâmetro 'caminho' não informado.";

        caminho = caminho.Trim();
        if (!File.Exists(caminho))
            return "Erro: arquivo não encontrado: " + caminho;

        string texto = File.ReadAllText(caminho);
        if (texto.Length > LimiteCaracteresArquivo)
            texto = texto.Substring(0, LimiteCaracteresArquivo);

        return texto;
    }
}
