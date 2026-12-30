using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;

namespace AgenteTucano.Services;

public class ModelDownloader
{
    private const int TamanhoBuffer = 81920;
    private const long BytesPorRelatorio = 1024 * 1024;
    private const int IntervaloRelatorioMs = 100;
    private const int MaxTentativas = 5;

    private static readonly HttpClient Http = new() { Timeout = Timeout.InfiniteTimeSpan };

    private CancellationTokenSource _cts = new();

    /// <summary>Cancela o download em andamento.</summary>
    public void Cancelar()
    {
        _cts.Cancel();
    }

    /// <summary>
    /// Baixa o arquivo para <paramref name="destino"/>. Se o arquivo já existir e tiver tamanho maior que zero,
    /// o download é pulado. Em falha de rede, tenta de novo (até 5 vezes) retomando o arquivo parcial.
    /// Reporta (total, baixado) a cada 100 ms ou 1 MB.
    /// </summary>
    public async Task BaixarAsync(string url, string destino, IProgress<(long total, long baixado)> progresso)
    {
        if (File.Exists(destino))
        {
            long existente = new FileInfo(destino).Length;
            if (existente > 0)
            {
                progresso?.Report((existente, existente));
                return;
            }
        }

        string? diretorio = Path.GetDirectoryName(destino);
        if (!string.IsNullOrEmpty(diretorio))
            Directory.CreateDirectory(diretorio);

        if (_cts.IsCancellationRequested)
            _cts = new CancellationTokenSource();
        CancellationToken ct = _cts.Token;

        string parcial = destino + ".part";
        Exception? ultimoErro = null;

        try
        {
            for (int tentativa = 1; tentativa <= MaxTentativas; tentativa++)
            {
                ct.ThrowIfCancellationRequested();

                long jaBaixado = File.Exists(parcial) ? new FileInfo(parcial).Length : 0;
                try
                {
                    await BaixarTentativaAsync(url, parcial, jaBaixado, progresso, ct);
                    File.Move(parcial, destino, overwrite: true);
                    return;
                }
                catch (Exception ex) when (ex is HttpRequestException or IOException or TaskCanceledException)
                {
                    ultimoErro = ex;
                    if (tentativa == MaxTentativas)
                        break;

                    await Task.Delay(TimeSpan.FromSeconds(Math.Min(10, tentativa * 2)), ct);
                }
            }
        }
        catch (OperationCanceledException)
        {
            ApagarParcial(parcial);
            throw;
        }

        throw new HttpRequestException(
            (ultimoErro?.Message ?? "Erro desconhecido") + " (após " + MaxTentativas + " tentativas)", ultimoErro);
    }

    private static async Task BaixarTentativaAsync(
        string url,
        string parcial,
        long jaBaixado,
        IProgress<(long total, long baixado)> progresso,
        CancellationToken ct)
    {
        using var requisicao = new HttpRequestMessage(HttpMethod.Get, url);
        if (jaBaixado > 0)
            requisicao.Headers.Range = new RangeHeaderValue(jaBaixado, null);

        using var resposta = await Http.SendAsync(requisicao, HttpCompletionOption.ResponseHeadersRead, ct);
        resposta.EnsureSuccessStatusCode();

        bool retomar = jaBaixado > 0 && resposta.StatusCode == HttpStatusCode.PartialContent;
        long inicio = retomar ? jaBaixado : 0;
        long total;
        if (retomar)
        {
            total = resposta.Content.Headers.ContentRange?.Length
                ?? (resposta.Content.Headers.ContentLength is long restante ? inicio + restante : -1);
        }
        else
        {
            total = resposta.Content.Headers.ContentLength ?? -1;
        }

        await using var origem = await resposta.Content.ReadAsStreamAsync(ct);

        var buffer = new byte[TamanhoBuffer];
        long baixado = inicio;
        long ultimoBytesReportados = inicio;
        long ultimoMsReportado = 0;
        var relogio = Stopwatch.StartNew();
        progresso?.Report((total, baixado));

        await using (var arquivo = new FileStream(
            parcial,
            retomar ? FileMode.Append : FileMode.Create,
            FileAccess.Write,
            FileShare.None,
            TamanhoBuffer,
            useAsync: true))
        {
            int lidos;
            while ((lidos = await origem.ReadAsync(buffer.AsMemory(0, buffer.Length), ct)) > 0)
            {
                await arquivo.WriteAsync(buffer.AsMemory(0, lidos), ct);
                baixado += lidos;

                long agoraMs = relogio.ElapsedMilliseconds;
                if (agoraMs - ultimoMsReportado >= IntervaloRelatorioMs || baixado - ultimoBytesReportados >= BytesPorRelatorio)
                {
                    progresso?.Report((total, baixado));
                    ultimoMsReportado = agoraMs;
                    ultimoBytesReportados = baixado;
                }
            }

            await arquivo.FlushAsync(ct);
        }

        progresso?.Report((total, baixado));
    }

    private static void ApagarParcial(string parcial)
    {
        try
        {
            if (File.Exists(parcial))
                File.Delete(parcial);
        }
        catch
        {
            // Ignora falha ao limpar o arquivo parcial.
        }
    }
}
