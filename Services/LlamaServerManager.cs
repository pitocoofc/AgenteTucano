using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO.Compression;
using AgenteTucano.Models;

namespace AgenteTucano.Services;

/// <summary>
/// Baixa o llama-server.exe (runtime do llama.cpp) quando falta e inicia os dois servidores
/// locais (Tucano e FunctionGemma) se ainda não estiverem respondendo.
/// </summary>
public sealed class LlamaServerManager : IDisposable
{
    private const int TempoLimiteProntoMs = 180_000;

    private static readonly HttpClient HealthHttp = new() { Timeout = TimeSpan.FromSeconds(3) };

    private readonly AppSettings _settings;
    private readonly ModelDownloader _downloader = new();
    private readonly List<Process> _processos = new();

    public LlamaServerManager(AppSettings settings)
    {
        _settings = settings;
    }

    public string CaminhoExecutavel => Environment.ExpandEnvironmentVariables(_settings.LlamaServerPath);

    private string PastaLlama => Path.GetDirectoryName(CaminhoExecutavel) ?? _settings.ModelsPath;

    /// <summary>Garante o runtime e inicia os servidores que ainda não respondem.</summary>
    public async Task PrepararAsync(IProgress<string> mensagens, CancellationToken ct = default)
    {
        bool tucanoOk = await RespondendoAsync(_settings.TucanoUrl, ct);
        bool gemmaOk = await RespondendoAsync(_settings.GemmaUrl, ct);
        if (tucanoOk && gemmaOk)
        {
            mensagens.Report("Servidores já estão rodando.");
            return;
        }

        await GarantirExecutavelAsync(mensagens, ct);

        if (!tucanoOk)
        {
            mensagens.Report("Iniciando Tucano na porta " + Porta(_settings.TucanoUrl) + "...");
            await IniciarServidorAsync("Tucano", _settings.TucanoUrl, CaminhoModelo(_settings.TucanoModelFileName), null, mensagens, ct);
        }

        if (!gemmaOk)
        {
            mensagens.Report("Iniciando FunctionGemma na porta " + Porta(_settings.GemmaUrl) + "...");
            await IniciarServidorAsync("FunctionGemma", _settings.GemmaUrl, CaminhoModelo(_settings.GemmaModelFileName), "--jinja", mensagens, ct);
        }

        mensagens.Report("Servidores prontos.");
    }

    /// <summary>Encerra apenas os processos de llama-server que este app iniciou.</summary>
    public void Parar()
    {
        _downloader.Cancelar();
        foreach (Process processo in _processos)
        {
            try
            {
                if (!processo.HasExited)
                    processo.Kill(entireProcessTree: true);
            }
            catch
            {
                // Ignora falha ao encerrar.
            }
            processo.Dispose();
        }
        _processos.Clear();
    }

    public void Dispose() => Parar();

    private string CaminhoModelo(string nomeArquivo) => Path.Combine(_settings.ModelsPath, nomeArquivo);

    private static int Porta(string urlChat) => new Uri(urlChat).Port;

    private async Task GarantirExecutavelAsync(IProgress<string> mensagens, CancellationToken ct)
    {
        string exe = CaminhoExecutavel;
        if (File.Exists(exe))
            return;

        ct.ThrowIfCancellationRequested();
        Directory.CreateDirectory(PastaLlama);

        string zip = Path.Combine(PastaLlama, "llama-server.zip");
        mensagens.Report("Baixando llama-server (runtime)...");

        var progresso = new ProgressoSincrono(p =>
        {
            if (p.total > 0)
            {
                mensagens.Report(string.Format(
                    CultureInfo.InvariantCulture,
                    "Baixando llama-server (runtime)... {0:F1} / {1:F1} MB",
                    p.baixado / 1048576.0, p.total / 1048576.0));
            }
        });

        await _downloader.BaixarAsync(_settings.LlamaServerDownloadUrl, zip, progresso);
        ct.ThrowIfCancellationRequested();

        mensagens.Report("Extraindo llama-server...");
        ZipFile.ExtractToDirectory(zip, PastaLlama, overwriteFiles: true);
        try
        {
            File.Delete(zip);
        }
        catch
        {
            // Ignora falha ao apagar o zip.
        }

        if (!File.Exists(exe))
        {
            // Alguns pacotes extraem os arquivos em uma subpasta.
            string? encontrado = Directory
                .GetFiles(PastaLlama, "llama-server.exe", SearchOption.AllDirectories)
                .FirstOrDefault();
            if (encontrado != null)
            {
                string origem = Path.GetDirectoryName(encontrado)!;
                foreach (string arquivo in Directory.GetFiles(origem))
                    File.Copy(arquivo, Path.Combine(PastaLlama, Path.GetFileName(arquivo)), overwrite: true);
            }
        }

        if (!File.Exists(exe))
            throw new InvalidOperationException("O pacote do llama-server não contém llama-server.exe.");
    }

    private async Task IniciarServidorAsync(
        string rotulo,
        string urlChat,
        string caminhoModelo,
        string? argumentoExtra,
        IProgress<string> mensagens,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var uri = new Uri(urlChat);

        var info = new ProcessStartInfo
        {
            FileName = CaminhoExecutavel,
            WorkingDirectory = PastaLlama,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        info.ArgumentList.Add("-m");
        info.ArgumentList.Add(caminhoModelo);
        info.ArgumentList.Add("--host");
        info.ArgumentList.Add(uri.Host);
        info.ArgumentList.Add("--port");
        info.ArgumentList.Add(uri.Port.ToString(CultureInfo.InvariantCulture));
        info.ArgumentList.Add("-c");
        info.ArgumentList.Add("2048");
        info.ArgumentList.Add("-np");
        info.ArgumentList.Add("1");
        if (!string.IsNullOrEmpty(argumentoExtra))
            info.ArgumentList.Add(argumentoExtra);

        string log = Path.Combine(PastaLlama, "llama-server-" + uri.Port + ".log");
        var processo = new Process { StartInfo = info, EnableRaisingEvents = true };
        var travasLog = new object();
        void GravarLog(string? linha)
        {
            if (linha == null)
                return;
            try
            {
                lock (travasLog)
                    File.AppendAllText(log, linha + Environment.NewLine);
            }
            catch
            {
                // Ignora falha de log.
            }
        }

        processo.OutputDataReceived += (_, e) => GravarLog(e.Data);
        processo.ErrorDataReceived += (_, e) => GravarLog(e.Data);

        try
        {
            File.WriteAllText(log, "");
            if (!processo.Start())
                throw new InvalidOperationException("Não foi possível iniciar llama-server.exe.");
        }
        catch (Win32Exception ex)
        {
            processo.Dispose();
            throw new InvalidOperationException("Falha ao iniciar llama-server.exe: " + ex.Message, ex);
        }

        processo.BeginOutputReadLine();
        processo.BeginErrorReadLine();
        _processos.Add(processo);

        var relogio = Stopwatch.StartNew();
        while (relogio.ElapsedMilliseconds < TempoLimiteProntoMs)
        {
            ct.ThrowIfCancellationRequested();

            if (processo.HasExited)
                throw new InvalidOperationException(
                    "O llama-server (" + rotulo + ") encerrou ao iniciar (código " + processo.ExitCode + "). Veja o log: " + log);

            if (await RespondendoAsync(urlChat, ct))
            {
                mensagens.Report(rotulo + " pronto.");
                return;
            }

            await Task.Delay(500, ct);
        }

        throw new InvalidOperationException(
            "O llama-server (" + rotulo + ") não ficou pronto em " + (TempoLimiteProntoMs / 1000) + " segundos. Veja o log: " + log);
    }

    private static async Task<bool> RespondendoAsync(string urlChat, CancellationToken ct)
    {
        try
        {
            var uri = new Uri(urlChat);
            string health = uri.Scheme + "://" + uri.Host + ":" + uri.Port.ToString(CultureInfo.InvariantCulture) + "/health";
            using var tempo = CancellationTokenSource.CreateLinkedTokenSource(ct);
            tempo.CancelAfter(TimeSpan.FromSeconds(2));
            using var resposta = await HealthHttp.GetAsync(health, tempo.Token);
            return resposta.IsSuccessStatusCode;
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return false;
        }
        catch (HttpRequestException)
        {
            return false;
        }
    }

    private sealed class ProgressoSincrono(Action<(long total, long baixado)> acao) : IProgress<(long total, long baixado)>
    {
        public void Report((long total, long baixado) valor) => acao(valor);
    }
}
