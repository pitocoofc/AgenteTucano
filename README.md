# AgenteTucano

Cliente de chat para Windows (C# / .NET 8 / WinForms) que usa dois servidores locais `llama-server`:

- **Tucano** (porta 8081): traduz a pergunta para inglês e formula a resposta final em português.
- **FunctionGemma** (porta 8082): gera a chamada de ferramenta (`calculadora` ou `ler_arquivo`).

## Como funciona

1. `TucanoClient.EnviarIntencao` envia a pergunta ao Tucano e recebe uma frase curta em inglês.
2. `GemmaClient.GerarChamada` envia a intenção ao FunctionGemma com a developer message e a lista de ferramentas no campo `tools` (o template `--jinja` do FunctionGemma transforma isso em `<start_function_declaration>`).
3. `ToolExecutor.ParseEExecutar` lê a chamada no formato `<start_function_call>call:NOME{param:<escape>valor<escape>}<end_function_call>` e executa a ferramenta localmente:
   - `calculadora`: aceita apenas `0-9 + - * / ( ) .` e calcula com `DataTable.Compute`.
   - `ler_arquivo`: lê o arquivo com `File.ReadAllText` e limita o texto a 2000 caracteres.
4. `TucanoClient.EnviarRespostaFinal` devolve o resultado ao Tucano, que responde em português.
5. A resposta aparece no chat.

## Estrutura

```
AgenteTucano/
├── AgenteTucano.csproj
├── Program.cs
├── MainForm.cs
├── MainForm.Designer.cs
├── Models/AppSettings.cs
├── Services/TucanoClient.cs
├── Services/GemmaClient.cs
├── Services/ToolExecutor.cs
├── Services/ModelDownloader.cs
├── Services/LlamaServerManager.cs
├── appsettings.json
├── README.md
└── .github/workflows/build.yml
```

## Requisitos

- Windows 10 ou 11, 64 bits.
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (só para compilar).
- Os dois modelos GGUF (o app baixa pelo botão **Baixar Modelos**, ou baixe manualmente para `%LOCALAPPDATA%\AgenteTucano\models`):
  - `models-0.5B-Q4_K_M.gguf` — https://huggingface.co/Polygl0t/Tucano3-0.5B-Instruct-GGUF/resolve/main/models-0.5B-Q4_K_M.gguf
  - `functiongemma-270m-it-q8_0.gguf` — https://huggingface.co/ggml-org/functiongemma-270m-it-GGUF/resolve/main/functiongemma-270m-it-q8_0.gguf
- O `llama-server.exe` é baixado automaticamente pelo app (build CPU x64 do [llama.cpp](https://github.com/ggml-org/llama.cpp/releases)) e fica em `%LOCALAPPDATA%\AgenteTucano\llama`.

## 1. Servidores llama-server

O app inicia os dois servidores sozinho quando os modelos existem:

- Se as portas 8081/8082 já respondem, o app usa os servidores existentes.
- Se o `llama-server.exe` não existe em `%LOCALAPPDATA%\AgenteTucano\llama`, o app baixa o pacote CPU x64 e extrai ali.
- O app abre `Tucano` (porta 8081) e `FunctionGemma` (porta 8082, com `--jinja`, `-c 2048 -np 1`) e espera o `/health` responder. Ao fechar a janela, o app encerra os servidores que iniciou.
- Logs: `%LOCALAPPDATA%\AgenteTucano\llama\llama-server-8081.log` e `llama-server-8082.log`.

Para usar um `llama-server.exe` com GPU ou de outra pasta, aponte `LlamaServerPath` no `appsettings.json` (ou a variável `AGENTETUCANO_LLAMA_SERVER_PATH`). Para usar servidores já rodando com GPU, suba-os manualmente:

```bat
llama-server.exe -m "%LOCALAPPDATA%\AgenteTucano\models\models-0.5B-Q4_K_M.gguf" --host 127.0.0.1 --port 8081 -c 4096 -ngl 99
llama-server.exe -m "%LOCALAPPDATA%\AgenteTucano\models\functiongemma-270m-it-q8_0.gguf" --host 127.0.0.1 --port 8082 -c 4096 -ngl 99 --jinja
```

Os endpoints usados pelo app são:

- `http://127.0.0.1:8081/v1/chat/completions`
- `http://127.0.0.1:8082/v1/chat/completions`

Em CPU fraca (ex.: Celeron com 2 núcleos) cada resposta pode levar 1–3 minutos; o timeout por requisição é de 10 minutos.

## 2. Configurar o app

O app lê o `appsettings.json` que fica ao lado do executável (ou na pasta atual). Copie o arquivo junto com o `.exe` se mover o app.

```json
{
  "TucanoUrl": "http://127.0.0.1:8081/v1/chat/completions",
  "GemmaUrl": "http://127.0.0.1:8082/v1/chat/completions",
  "ModelsDirectory": "%LOCALAPPDATA%\\AgenteTucano\\models",
  "TucanoModelUrl": "https://huggingface.co/Polygl0t/Tucano3-0.5B-Instruct-GGUF/resolve/main/models-0.5B-Q4_K_M.gguf",
  "GemmaModelUrl": "https://huggingface.co/ggml-org/functiongemma-270m-it-GGUF/resolve/main/functiongemma-270m-it-q8_0.gguf",
  "TucanoModelFileName": "models-0.5B-Q4_K_M.gguf",
  "GemmaModelFileName": "functiongemma-270m-it-q8_0.gguf",
  "LlamaServerPath": "%LOCALAPPDATA%\\AgenteTucano\\llama\\llama-server.exe",
  "LlamaServerDownloadUrl": "https://github.com/ggml-org/llama.cpp/releases/download/b13810/llama-b13810-bin-win-cpu-x64.zip"
}
```

Também é possível sobrescrever os valores com variáveis de ambiente:

| Variável | Campo |
| --- | --- |
| `AGENTETUCANO_TUCANO_URL` | `TucanoUrl` |
| `AGENTETUCANO_GEMMA_URL` | `GemmaUrl` |
| `AGENTETUCANO_MODELS_DIRECTORY` | `ModelsDirectory` |
| `AGENTETUCANO_LLAMA_SERVER_PATH` | `LlamaServerPath` |

`ModelsDirectory` aceita variáveis de ambiente do Windows, como `%LOCALAPPDATA%`.

## 3. Rodar o app

**Durante o desenvolvimento:**

```bash
cd AgenteTucano
dotnet run
```

**Executável único (self-contained win-x64):**

```bash
cd AgenteTucano
dotnet publish -c Release -r win-x64 --self-contained true -o publish
```

O resultado fica em `publish\`: `AgenteTucano.exe` (não precisa de .NET instalado) e `appsettings.json`. Copie os dois arquivos juntos.

## 4. Usar o app

1. Na primeira execução, o app verifica se os dois modelos existem em `ModelsDirectory`.
2. Se faltar algum, o status mostra **Modelos não encontrados** e o botão **Baixar Modelos** fica habilitado. Clique nele: o download mostra barra de progresso, MB baixados e velocidade (MB/s). Em falha de rede o download tenta de novo até 5 vezes, retomando do ponto onde parou. Fechar a janela cancela o download.
3. Com os modelos no lugar, o app baixa o `llama-server.exe` (se faltar) e inicia os servidores; o chat mostra `Iniciando Tucano...`, `Tucano pronto.` etc.
4. Digite a pergunta em português e pressione **Enter** (ou clique em **Enviar**). Use **Shift+Enter** para nova linha.
5. O chat mostra cada etapa: `Tucano traduzindo...`, `Gemma gerando chamada...`, `Executando ferramenta...`, `Tucano formulando resposta...`.

Exemplos de perguntas:

- `Quanto é (12 + 8) * 3 / 5?` → usa `calculadora`.
- `Leia o arquivo C:\temp\notas.txt e me diga o que tem nele.` → usa `ler_arquivo`.

## Erros comuns

| Mensagem no chat | Causa provável |
| --- | --- |
| `Servidor não respondeu. Verifique se o llama-server está rodando em ...` | O `llama-server` daquela porta não está rodando, ou a URL está errada. |
| `Timeout na requisição` | O servidor demorou mais de 10 minutos para responder. |
| `Resposta inválida do servidor` | O servidor respondeu algo que não é o JSON esperado de `/v1/chat/completions`. |
| `Não foi possível interpretar a chamada. Saída bruta: ...` | O FunctionGemma não devolveu uma chamada de ferramenta válida. A saída bruta aparece no chat. |

## GitHub Actions

`.github/workflows/build.yml` compila no `windows-latest` com .NET 8 a cada push na branch `main` (ou manualmente em **Run workflow**):

- `dotnet restore`
- `dotnet build --configuration Release --no-restore`
- `dotnet publish -c Release -r win-x64 --self-contained true -o publish`
- Upload do artefato `AgenteTucano-win-x64` com o conteúdo de `publish/`.

O workflow não baixa modelos. Os modelos são baixados pelo botão **Baixar Modelos** dentro do app.
