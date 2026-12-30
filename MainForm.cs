using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using AgenteTucano.Models;
using AgenteTucano.Services;

namespace AgenteTucano;

public partial class MainForm : Form
{
    private static readonly Color CorUsuario = Color.FromArgb(0, 70, 190);
    private static readonly Color CorTexto = Color.FromArgb(20, 20, 20);
    private static readonly Color CorStatus = Color.FromArgb(110, 110, 110);
    private static readonly Color CorErro = Color.FromArgb(200, 30, 30);

    private const string PrefixoParseError = "PARSE_ERROR: ";

    private readonly AppSettings _settings;
    private readonly TucanoClient _tucano;
    private readonly GemmaClient _gemma;
    private readonly ModelDownloader _downloader = new();
    private readonly LlamaServerManager _servidores;
    private readonly CancellationTokenSource _vidaCts = new();
    private readonly Font _fonteNegrito;
    private readonly Font _fonteItalico;

    private bool _ocupado;
    private bool _baixando;
    private bool _iniciando;
    private bool _servidoresProntos;

    public MainForm(AppSettings settings)
    {
        _settings = settings;
        _tucano = new TucanoClient(settings);
        _gemma = new GemmaClient(settings);
        _servidores = new LlamaServerManager(settings);
        InitializeComponent();
        _fonteNegrito = new Font(richChat.Font, FontStyle.Bold);
        _fonteItalico = new Font(richChat.Font, FontStyle.Italic);
    }

    private string CaminhoModeloTucano => Path.Combine(_settings.ModelsPath, _settings.TucanoModelFileName);
    private string CaminhoModeloGemma => Path.Combine(_settings.ModelsPath, _settings.GemmaModelFileName);
    private bool ModelosCompletos => ArquivoExiste(CaminhoModeloTucano) && ArquivoExiste(CaminhoModeloGemma);

    private static bool ArquivoExiste(string caminho)
    {
        try
        {
            var info = new FileInfo(caminho);
            return info.Exists && info.Length > 0;
        }
        catch
        {
            return false;
        }
    }

    // ---------------------------------------------------------------------
    // Eventos do formulário
    // ---------------------------------------------------------------------

    private void MainForm_Load(object? sender, EventArgs e)
    {
        // Painel superior com 70% da altura, inferior com 30%.
        splitContainer1.SplitterDistance = Math.Max(
            splitContainer1.Panel1MinSize,
            (int)(splitContainer1.Height * 0.70));

        if (!string.IsNullOrEmpty(_settings.LoadError))
        {
            AppendErro("Não foi possível ler o appsettings.json (" + _settings.LoadError + "). Usando as configurações padrão.");
        }
        else
        {
            AppendStatusChat("Tucano: " + _settings.TucanoUrl);
            AppendStatusChat("FunctionGemma: " + _settings.GemmaUrl);
        }
        AppendStatusChat("Pasta de modelos: " + _settings.ModelsPath);

        VerificarModelos();

        if (ModelosCompletos)
            _ = PrepararServidoresAsync();
    }

    private void MainForm_FormClosing(object? sender, FormClosingEventArgs e)
    {
        _vidaCts.Cancel();
        _downloader.Cancelar();
        _servidores.Parar();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _servidores.Dispose();
        _vidaCts.Dispose();
        _fonteNegrito.Dispose();
        _fonteItalico.Dispose();
        base.OnFormClosed(e);
    }

    private async void btnEnviar_Click(object? sender, EventArgs e)
    {
        await EnviarMensagemAsync();
    }

    private void txtEntrada_KeyDown(object? sender, KeyEventArgs e)
    {
        // Enter envia. Shift+Enter e Ctrl+Enter inserem nova linha.
        if (e.KeyCode == Keys.Enter && !e.Shift && !e.Control)
        {
            e.SuppressKeyPress = true;
            e.Handled = true;
            _ = EnviarMensagemAsync();
        }
    }

    private void btnLimpar_Click(object? sender, EventArgs e)
    {
        if (_ocupado || _baixando || _iniciando)
            return;

        richChat.Clear();
        lblStatus.Text = ModelosCompletos ? "Modelos encontrados" : "Modelos não encontrados";
    }

    // ---------------------------------------------------------------------
    // Fluxo da mensagem
    // ---------------------------------------------------------------------

    private async Task EnviarMensagemAsync()
    {
        if (_ocupado || _baixando || _iniciando)
            return;

        string pergunta = txtEntrada.Text.Trim();
        if (pergunta.Length == 0)
            return;

        txtEntrada.Clear();
        AppendUsuario(pergunta);
        DefinirOcupado(true);

        try
        {
            // 1. Tucano traduz a intenção para inglês.
            DefinirStatus("Tucano traduzindo...");
            string intencao = await _tucano.EnviarIntencao(pergunta);
            if (string.IsNullOrWhiteSpace(intencao))
                throw new InvalidOperationException("O Tucano retornou uma resposta vazia.");

            // 2. FunctionGemma gera a chamada de ferramenta.
            DefinirStatus("Gemma gerando chamada...");
            string chamada = await _gemma.GerarChamada(intencao);

            // 3. Parse e execução local da ferramenta.
            DefinirStatus("Executando ferramenta...");
            string resultado = await Task.Run(() => ToolExecutor.ParseEExecutar(chamada));

            if (resultado.StartsWith(PrefixoParseError, StringComparison.Ordinal))
            {
                AppendErro("Não foi possível interpretar a chamada. Saída bruta: " + resultado.Substring(PrefixoParseError.Length));
                return;
            }

            // 4. Tucano formula a resposta final em português.
            DefinirStatus("Tucano formulando resposta...");
            string resposta = await _tucano.EnviarRespostaFinal(pergunta, resultado);
            AppendAgente(string.IsNullOrWhiteSpace(resposta) ? "(o Tucano não retornou texto)" : resposta);
        }
        catch (HttpRequestException ex)
        {
            AppendErro(ex.Message);
        }
        catch (TaskCanceledException)
        {
            AppendErro("Timeout na requisição");
        }
        catch (JsonException)
        {
            AppendErro("Resposta inválida do servidor");
        }
        catch (Exception ex)
        {
            AppendErro(ex.Message);
        }
        finally
        {
            DefinirOcupado(false);
            if (!_baixando && !_iniciando)
                lblStatus.Text = _servidoresProntos ? "Pronto" : (ModelosCompletos ? "Servidor não iniciado" : "Modelos não encontrados");
        }
    }

    private void DefinirOcupado(bool ocupado)
    {
        _ocupado = ocupado;
        AtualizarBotoes();
    }

    private void AtualizarBotoes()
    {
        bool livre = !_ocupado && !_baixando && !_iniciando;
        btnEnviar.Enabled = livre;
        btnLimpar.Enabled = livre;
        btnBaixar.Enabled = livre && !ModelosCompletos;
        txtEntrada.Enabled = !_baixando;
        UseWaitCursor = _ocupado;
    }

    private void DefinirStatus(string texto)
    {
        lblStatus.Text = texto;
        AppendStatusChat(texto);
    }

    // ---------------------------------------------------------------------
    // Download dos modelos
    // ---------------------------------------------------------------------

    private void VerificarModelos()
    {
        bool completos = ModelosCompletos;
        btnBaixar.Enabled = !completos;
        if (completos)
        {
            lblStatus.Text = "Modelos encontrados";
        }
        else
        {
            lblStatus.Text = "Modelos não encontrados";
            AppendStatusChat("Modelos não encontrados em " + _settings.ModelsPath + ". Use o botão \"Baixar Modelos\".");
        }
    }

    private async void btnBaixar_Click(object? sender, EventArgs e)
    {
        if (_baixando || _ocupado || _iniciando)
            return;

        _baixando = true;
        txtEntrada.Enabled = false;
        btnEnviar.Enabled = false;
        btnLimpar.Enabled = false;
        btnBaixar.Enabled = false;
        progressBar.Value = 0;
        progressBar.Style = ProgressBarStyle.Marquee;
        progressBar.Visible = true;

        try
        {
            await BaixarModeloAsync("Tucano", _settings.TucanoModelUrl, CaminhoModeloTucano);
            await BaixarModeloAsync("FunctionGemma", _settings.GemmaModelUrl, CaminhoModeloGemma);

            AppendStatusChat("Modelos salvos em " + _settings.ModelsPath + ".");
            lblStatus.Text = "Modelos encontrados";
        }
        catch (OperationCanceledException)
        {
            AppendStatusChat("Download cancelado.");
            lblStatus.Text = "Download cancelado";
        }
        catch (HttpRequestException ex)
        {
            AppendErro("Falha no download: " + ex.Message);
            lblStatus.Text = "Falha no download";
        }
        catch (Exception ex)
        {
            AppendErro("Falha no download: " + ex.Message);
            lblStatus.Text = "Falha no download";
        }
        finally
        {
            _baixando = false;
            progressBar.Visible = false;
            progressBar.Value = 0;
            progressBar.Style = ProgressBarStyle.Continuous;
            txtEntrada.Enabled = true;
            AtualizarBotoes();
        }

        if (ModelosCompletos)
            await PrepararServidoresAsync();
    }

    // ---------------------------------------------------------------------
    // Início automático dos servidores llama-server
    // ---------------------------------------------------------------------

    private async Task PrepararServidoresAsync()
    {
        if (_ocupado || _baixando || _iniciando || !ModelosCompletos || _vidaCts.IsCancellationRequested)
            return;

        _iniciando = true;
        AtualizarBotoes();

        try
        {
            lblStatus.Text = "Verificando servidores...";
            var mensagens = new Progress<string>(mensagem =>
            {
                lblStatus.Text = mensagem;
                AppendStatusChat(mensagem);
            });
            await _servidores.PrepararAsync(mensagens, _vidaCts.Token);
            _servidoresProntos = true;
            lblStatus.Text = "Pronto";
        }
        catch (OperationCanceledException)
        {
            // A janela está fechando.
        }
        catch (Exception ex)
        {
            _servidoresProntos = false;
            AppendErro("Não foi possível iniciar o llama-server: " + ex.Message);
            lblStatus.Text = "Servidor não iniciado";
        }
        finally
        {
            _iniciando = false;
            AtualizarBotoes();
        }
    }

    private async Task BaixarModeloAsync(string rotulo, string url, string destino)
    {
        if (ArquivoExiste(destino))
        {
            AppendStatusChat("Modelo " + rotulo + " já existe, download ignorado.");
            return;
        }

        AppendStatusChat("Baixando modelo " + rotulo + "...");
        lblStatus.Text = "Baixando " + rotulo + "...";

        var relogio = Stopwatch.StartNew();
        var progresso = new Progress<(long total, long baixado)>(p => MostrarProgresso(rotulo, p, relogio.Elapsed));
        await _downloader.BaixarAsync(url, destino, progresso);
    }

    private void MostrarProgresso(string rotulo, (long total, long baixado) p, TimeSpan decorrido)
    {
        double segundos = Math.Max(decorrido.TotalSeconds, 0.001);
        double mb = p.baixado / 1048576.0;
        double mbps = mb / segundos;
        string velocidade = mbps.ToString("F1", CultureInfo.InvariantCulture) + " MB/s";

        if (p.total > 0)
        {
            if (progressBar.Style != ProgressBarStyle.Continuous)
            {
                progressBar.Style = ProgressBarStyle.Continuous;
                progressBar.Maximum = 1000;
            }
            progressBar.Maximum = 1000;
            progressBar.Value = (int)Math.Clamp(p.baixado * 1000.0 / p.total, 0, 1000);

            double totalMb = p.total / 1048576.0;
            double pct = p.baixado * 100.0 / p.total;
            lblStatus.Text = string.Format(
                CultureInfo.InvariantCulture,
                "{0}: {1:F1} / {2:F1} MB ({3:F0}%) - {4}",
                rotulo, mb, totalMb, pct, velocidade);
        }
        else
        {
            if (progressBar.Style != ProgressBarStyle.Marquee)
                progressBar.Style = ProgressBarStyle.Marquee;

            lblStatus.Text = string.Format(
                CultureInfo.InvariantCulture,
                "{0}: {1:F1} MB - {2}",
                rotulo, mb, velocidade);
        }
    }

    // ---------------------------------------------------------------------
    // Escrita no chat
    // ---------------------------------------------------------------------

    private void Append(string texto, Color cor, Font fonte)
    {
        if (richChat.IsDisposed)
            return;

        richChat.SelectionStart = richChat.TextLength;
        richChat.SelectionLength = 0;
        richChat.SelectionFont = fonte;
        richChat.SelectionColor = cor;
        richChat.AppendText(texto);
        richChat.SelectionStart = richChat.TextLength;
        richChat.ScrollToCaret();
    }

    private void AppendUsuario(string texto)
    {
        if (richChat.TextLength > 0)
            Append("\n", CorTexto, richChat.Font);
        Append("Você: ", CorUsuario, _fonteNegrito);
        Append(texto + "\n", CorTexto, richChat.Font);
    }

    private void AppendAgente(string texto)
    {
        if (richChat.TextLength > 0)
            Append("\n", CorTexto, richChat.Font);
        Append("Tucano: ", CorTexto, _fonteNegrito);
        Append(texto + "\n", CorTexto, richChat.Font);
    }

    private void AppendStatusChat(string texto)
    {
        Append("  [" + texto + "]\n", CorStatus, _fonteItalico);
    }

    private void AppendErro(string texto)
    {
        Append("ERRO: " + texto + "\n", CorErro, _fonteNegrito);
    }
}
