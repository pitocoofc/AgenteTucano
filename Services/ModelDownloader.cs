using System.Diagnostics;

namespace AgenteTucano.Services;

public class ModelDownloader
{
    private const int TamanhoBuffer = 81920;
    private const long BytesPorRelatorio = 1024 * 1024;
    private const int IntervaloRelatorioMs = 100;

    private static readonly HttpClient Http = new() { Timeout = Timeout.InfiniteTimeSpan };

    private CancellationTokenSource _cts = new();

    /// <summary>Cancela o download em andamento.</summary>
    public void Cancelar()
    {
        _cts.Cancel();
    }

    /// <summary>
    /// Baixa o arquivo para <paramref name="destino"/>. Se o arquivo já existir e tiver tamanho maior que zero,
    /// o download é pulado. Reporta (total, baixado) a cada 100 ms ou 1 MB.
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

        try
        {
            using var resposta = await Http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
            resposta.EnsureSuccessStatusCode();

            long total = resposta.Content.Headers.ContentLength ?? -1;
            await using var origem = await resposta.Content.ReadAsStreamAsync(ct);

            var buffer = new byte[TamanhoBuffer];
            long baixado = 0;
            long ultimoBytesReportados = 0;
            long ultimoMsReportado = 0;
            var relogio = Stopwatch.StartNew();
            progresso?.Report((total, 0));

            await using (var arquivo = new FileStream(parcial, FileMode.Create, FileAccess.Write, FileShare.None, TamanhoBuffer, useAsync: true))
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
            File.Move(parcial, destino, overwrite: true);
        }
        catch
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
            throw;
        }
    }
}
