# AgenteTucano

Cliente de chat para Windows (C# / .NET 8 / WinForms) que usa dois servidores locais `llama-server`:

- **Tucano** (porta 8081): traduz a pergunta para inglês e formula a resposta final em português.
- **FunctionGemma** (porta 8082): gera a chamada de ferramenta (`calculadora` ou `ler_arquivo`).

## Como funciona

1. `TucanoClient.EnviarIntencao` envia a pergunta ao Tucano e recebe uma frase curta em inglês.
2. `GemmaClient.GerarChamada` envia a intenção ao FunctionGemma com a lista de ferramentas na developer message.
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
├── appsettings.json
├── README.md
└── .github/workflows/build.yml
```

## Requisitos

- Windows 10 ou 11, 64 bits.
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).
- [llama.cpp](https://github.com/ggml-org/llama.cpp/releases) com `llama-server.exe` (build para Windows, com suporte a GPU se você tiver placa compatível).
- Os dois modelos GGUF (o app baixa pelo botão **Baixar Modelos**, ou baixe manualmente para `%LOCALAPPDATA%\AgenteTucano\models`):
  - `models-0.5B-Q4_K_M.gguf` — https://huggingface.co/Polygl0t/Tucano3-0.5B-Instruct-GGUF/resolve/main/models-0.5B-Q4_K_M.gguf
  - `functiongemma-270m-it-q8_0.gguf` — https://huggingface.co/ggml-org/functiongemma-270m-it-GGUF/resolve/main/functiongemma-270m-it-q8_0.gguf

## 1. Iniciar os servidores

Abra dois terminais na pasta do `llama.cpp` (onde está o `llama-server.exe`).

**Terminal 1 — Tucano (porta 8081):**

```bat
llama-server.exe -m "%LOCALAPPDATA%\AgenteTucano\models\models-0.5B-Q4_K_M.gguf" --host 127.0.0.1 --port 8081 -c 4096 -ngl 99
```

**Terminal 2 — FunctionGemma (porta 8082):**

```bat
llama-server.exe -m "%LOCALAPPDATA%\AgenteTucano\models\functiongemma-270m-it-q8_0.gguf" --host 127.0.0.1 --port 8082 -c 4096 -ngl 99 --jinja
```

Ajustes conforme a sua máquina:

- `-ngl 99`: coloca todas as camadas na GPU. Use `-ngl 0` para rodar só na CPU.
- `-c 4096`: tamanho do contexto. Valores menores usam menos memória.

Os endpoints usados pelo app são:

- `http://127.0.0.1:8081/v1/chat/completions`
- `http://127.0.0.1:8082/v1/chat/completions`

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
  "GemmaModelFileName": "functiongemma-270m-it-q8_0.gguf"
}
```

Também é possível sobrescrever os valores com variáveis de ambiente:

| Variável | Campo |
| --- | --- |
| `AGENTETUCANO_TUCANO_URL` | `TucanoUrl` |
| `AGENTETUCANO_GEMMA_URL` | `GemmaUrl` |
| `AGENTETUCANO_MODELS_DIRECTORY` | `ModelsDirectory` |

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
2. Se faltar algum, o status mostra **Modelos não encontrados** e o botão **Baixar Modelos** fica habilitado. Clique nele: o download mostra barra de progresso, MB baixados e velocidade (MB/s). Fechar a janela cancela o download.
3. Digite a pergunta em português e pressione **Enter** (ou clique em **Enviar**). Use **Shift+Enter** para nova linha.
4. O chat mostra cada etapa: `Tucano traduzindo...`, `Gemma gerando chamada...`, `Executando ferramenta...`, `Tucano formulando resposta...`.

Exemplos de perguntas:

- `Quanto é (12 + 8) * 3 / 5?` → usa `calculadora`.
- `Leia o arquivo C:\temp\notas.txt e me diga o que tem nele.` → usa `ler_arquivo`.

## Erros comuns

| Mensagem no chat | Causa provável |
| --- | --- |
| `Servidor não respondeu. Verifique se o llama-server está rodando em ...` | O `llama-server` daquela porta não está rodando, ou a URL está errada. |
| `Timeout na requisição` | O servidor demorou mais de 3 minutos para responder. |
| `Resposta inválida do servidor` | O servidor respondeu algo que não é o JSON esperado de `/v1/chat/completions`. |
| `Não foi possível interpretar a chamada. Saída bruta: ...` | O FunctionGemma não devolveu uma chamada de ferramenta válida. A saída bruta aparece no chat. |

## GitHub Actions

`.github/workflows/build.yml` compila no `windows-latest` com .NET 8 a cada push na branch `main` (ou manualmente em **Run workflow**):

- `dotnet restore`
- `dotnet build --configuration Release --no-restore`
- `dotnet publish -c Release -r win-x64 --self-contained true -o publish`
- Upload do artefato `AgenteTucano-win-x64` com o conteúdo de `publish/`.

O workflow não baixa modelos. Os modelos são baixados pelo botão **Baixar Modelos** dentro do app.
