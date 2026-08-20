# Relatório Bug Finder — Sprint 10 (Presentation.Text: Modo Texto + Input do Usuário) v3

> **Branch:** `fix/processo-real-excecoes-parsing-dataset`
> **Data:** 2026-08-20
> **Commit testado:** working tree não commitado (correção dos Bugs 1/2/3 do `bug_report_iteration_10_bug_finder_v2.md`, aplicada sobre `f8a2460`)
> **Propósito:** rodada de verificação **independente e adversarial** das 3 correções alegadas pelo code-specialist (tratamento de exceção em `Program.cs`, parsing robusto de argumentos, dataset de produção versionado), sem confiar apenas no relato manual do code-specialist. Esta rodada não corrige nada, apenas reporta.

## Resumo

| Métrica | Valor |
|---------|-------|
| Total de cenários testados | 17 |
| Bugs encontrados | 4 |
| 🔴 Crítico | 0 |
| 🟠 Alto | 1 |
| 🟡 Médio | 0 |
| 🟢 Baixo | 3 |
| ⚪ Info | 0 |

## Bugs por Severidade

## Bug 1 — Save com JSON sintaticamente inválido ("corrompido") não é capturado por `Program.Main`; processo aborta com stack trace crua e `SIGABRT` (exit code 134), apesar de a correção do Bug 1 do v2 alegar cobrir exatamente esse caso

- Severidade: 🟠 Alto
- RF/RN violado: RF-23/RF-24/RF-25 (robustez do ponto de entrada) — regressão direta do objetivo da própria correção sendo validada: tanto o comentário XML de `Program.Main` (`src/App/Program.cs`, linha ~56-58: "save ausente/corrompido") quanto `docs/progress/iteration_10.md` ("save ausente/corrompido em `SeasonLoadService.Carregar`") afirmam explicitamente que "save corrompido" está coberto pelo novo `try/catch`. Não está — apenas "save ausente" (`FileNotFoundException`) está.
- Passos:
  1. Gerar um arquivo de save com conteúdo que não é JSON válido (não apenas com schema errado): `printf '{ isto nao eh json valido !!! ][' > /tmp/save_corrompido.json`.
  2. Rodar o binário real: `dotnet src/App/bin/Debug/net8.0/App.dll <dados-válidos> --continuar /tmp/save_corrompido.json`.
  3. Observar a saída e o código de saída do processo (`echo $?`).
- Atual:
  ```
  Fut Simulator — temporada iniciada.
  Unhandled exception. System.Text.Json.JsonReaderException: 'i' is an invalid start of a property name. Expected a '"'. LineNumber: 0 | BytePositionInLine: 2.
     at System.Text.Json.ThrowHelper.ThrowJsonReaderException(...)
     at System.Text.Json.Utf8JsonReader.ReadSingleSegment()
     at System.Text.Json.Utf8JsonReader.Read()
     at System.Text.Json.JsonDocument.Parse(...)
     at FutSimulator.Persistence.SeasonLoadService.GarantirSchemaVersionCompativel(String json, String caminho) in .../src/Persistence/SeasonLoadService.cs:line 192
     at FutSimulator.Persistence.SeasonLoadService.Carregar(String caminho) in .../src/Persistence/SeasonLoadService.cs:line 116
     at FutSimulator.App.CompositionRoot.CarregarERetomar(...) in .../src/AppCore/CompositionRoot.cs:line 294
     at FutSimulator.App.Program.Executar(String[] args) in .../src/App/Program.cs:line 105
     at FutSimulator.App.Program.Main(String[] args) in .../src/App/Program.cs:line 70
  ```
  Processo termina com `Abortado (imagem do núcleo gravada)` / exit code **134** (SIGABRT do runtime .NET para exceção não tratada em Linux), não o `ExitCode = 1` amigável que a correção do Bug 1 (v2) prometeu para "save corrompido". Causa raiz: `SeasonLoadService.GarantirSchemaVersionCompativel` (`src/Persistence/SeasonLoadService.cs:192`) chama `JsonDocument.Parse(json)` diretamente sobre o conteúdo bruto do arquivo, sem `try/catch` — se o texto não for JSON sintaticamente válido, lança `System.Text.Json.JsonReaderException` (subclasse de `JsonException`), um tipo **não incluído** no filtro `when (ex is InvalidOperationException or FileNotFoundException or ArgumentException)` de `Program.Main`.
  - Confirmado que a distinção é sutil e fácil de não perceber: um save com JSON *sintaticamente válido* mas de "shape" errado (ex.: `{"x": 1}` ou o número `1` sozinho) **é** capturado — porque nesse caso o erro vem de `JsonElement.GetProperty`/`TryGetProperty` sobre um `JsonElement` do tipo errado, que o System.Text.Json lança como `InvalidOperationException` (já coberto pelo filtro). Só o caso de sintaxe JSON quebrada (arquivo truncado, editado à mão incorretamente, corrupção de disco/gravação incompleta — cenários realistas de "save corrompido") usa o caminho não coberto.
- Esperado: qualquer forma de corrupção do arquivo de save — sintaxe JSON inválida ou schema/shape inválido — deveria produzir a mesma mensagem amigável + `ExitCode = 1` sem stack trace, consistente com o que o próprio comentário de `Program.Main` e o `iteration_10.md` já afirmam estar coberto. A correção mais direta é envolver a chamada a `JsonDocument.Parse` dentro de `GarantirSchemaVersionCompativel` (e/ou o `JsonSerializer.Deserialize` da linha 118) em um `try/catch (JsonException)` que relança como `InvalidOperationException` com mensagem de domínio (mesmo padrão já usado pelo `LOAD_ERROR` de `ClubeLoader.Load`, que captura genericamente ao redor de `JsonDocument.Parse`) — ou adicionar `JsonException`/`System.Text.Json.JsonException` à lista de tipos capturados em `Program.Main`.
- Teste sugerido: `Main_Continuar_SaveComJsonSintaticamenteInvalido_ExibeMensagemAmigavelSemStackTrace` — grava um arquivo de save com conteúdo não-JSON (ex.: `"{ nao eh json valido"`), invoca `Program.Main(new[] { dadosDir, "--continuar", caminhoDoSaveCorrompido })` e confirma `Assert.Contains("Erro:", erro)`, `Assert.DoesNotContain("Unhandled exception", erro)`, `Assert.NotEqual(0, Environment.ExitCode)` — mesmo padrão já usado por `Main_NovoJogo_DraftSemCandidatosSuficientes_ExibeMensagemAmigavelSemStackTrace`, mas para o caminho de `--continuar`/JSON malformado especificamente, que nenhum teste hoje cobre.

## Bug 2 — Leftover de depuração commitado em `tests/App/ProgramSmokeTests.cs`: escreve em `/tmp/debug_exc.txt` a cada execução de teste

- Severidade: 🟢 Baixo
- RF/RN violado: nenhum RF/RN — higiene de código/teste
- Passos:
  1. Ler `tests/App/ProgramSmokeTests.cs`, método `Main_NovoJogo_AcionaOFluxoRealETrasOMenuDoLacoDeTemporada`, linha 226-228.
  2. Rodar `dotnet test --filter Main_NovoJogo_AcionaOFluxoRealETrasOMenuDoLacoDeTemporada`.
  3. Verificar `/tmp/debug_exc.txt`.
- Atual:
  ```csharp
  catch (InvalidOperationException exTemp2)
  {
      File.WriteAllText("/tmp/debug_exc.txt", exTemp2.ToString());
      // A entrada cíclica é finita...
  }
  ```
  O nome da variável (`exTemp2`) e a escrita incondicional em um caminho absoluto de `/tmp` são artefatos de depuração que sobraram no código commitado — todo `dotnet test` (CI incluído) grava um arquivo fora do repositório sem necessidade, e o nome da variável não segue nenhuma convenção do projeto.
- Esperado: remover a linha `File.WriteAllText(...)` e renomear a variável para algo como `exSuppressed`/`_` (descartada), mantendo apenas o comentário explicativo já presente logo abaixo.
- Teste sugerido: não aplicável (é limpeza de código, não um comportamento a testar) — apontar em code review.

## Bug 3 — Flags desconhecidas/inválidas (ex.: `--flag-desconhecida-xyz`) são silenciosamente ignoradas, sem aviso nem erro

- Severidade: 🟢 Baixo
- RF/RN violado: RF-23/RF-24 (usabilidade de argumentos de linha de comando)
- Passos:
  1. Rodar `dotnet src/App/bin/Debug/net8.0/App.dll --flag-desconhecida-xyz`.
  2. Observar a saída.
- Atual: o processo ignora silenciosamente `--flag-desconhecida-xyz` (não é uma `FlagsComValor`, começa com `--` então também não é tratada como posicional por `ObterArgumentosPosicionais`) e segue em frente como se nenhum argumento tivesse sido passado, usando o dataset padrão (`Dados/` versionado) e modo `NovoJogo`. Um usuário que digitou um argumento errado (typo em `--continuar`, por exemplo `--continur`) não recebe nenhum aviso de que o argumento foi ignorado — o comportamento observável (novo jogo iniciado) pode mascarar a intenção real do usuário (ex.: retomar um save).
- Esperado: qualquer token começando com `--` que não seja uma flag reconhecida (`--novo-jogo`, `--continuar`, `--save`) deveria gerar um erro claro (ex.: `ArgumentException("Argumento desconhecido: '--flag-desconhecida-xyz'.")`, já capturado pelo `try/catch` existente) em vez de ser silenciosamente descartado — especialmente relevante para erros de digitação em `--continuar`.
- Teste sugerido: teste parametrizado que roda `Program.Main` com uma flag desconhecida (`--continur <save>` por exemplo) e confirma que o modo resolvido não é silenciosamente `NovoJogo` quando a intenção clara era `--continuar` com erro de digitação — ou, no mínimo, que uma flag totalmente desconhecida gera erro em vez de ser ignorada.

## Bug 4 — Flags conflitantes (`--novo-jogo` e `--continuar <save>` juntos) são resolvidas silenciosamente por ordem de aparição em `args`, sem aviso de conflito

- Severidade: 🟢 Baixo
- RF/RN violado: RF-23/RF-24 (usabilidade de argumentos de linha de comando)
- Passos:
  1. Rodar `dotnet src/App/bin/Debug/net8.0/App.dll <dados> --novo-jogo --continuar /tmp/algum_save.json`.
  2. Rodar a ordem inversa: `dotnet src/App/bin/Debug/net8.0/App.dll <dados> --continuar /tmp/algum_save.json --novo-jogo`.
  3. Comparar o modo efetivamente escolhido.
- Atual: `InterpretarModo` (`src/App/Program.cs`) percorre `args` em ordem e retorna assim que encontra `--continuar` OU `--novo-jogo`, o que vier primeiro no array — ou seja, o modo resolvido depende da posição relativa das duas flags na linha de comando, não de uma prioridade documentada ou de um erro de conflito. Confirmado experimentalmente: com `--novo-jogo` antes, o modo é `NovoJogo` (ignora `--continuar` silenciosamente); com `--continuar` antes, o modo é `Continuar` (ignora `--novo-jogo` silenciosamente). O mesmo padrão de "primeiro-que-aparece-vence" ocorre em `ObterCaminhoDeSave` para `--save` repetido (duas ocorrências de `--save <valor>` usam a primeira, não a última nem um erro).
- Esperado: passar `--novo-jogo` e `--continuar <save>` simultaneamente é uma combinação de intenção ambígua/contraditória do usuário — o comportamento mais seguro é rejeitar explicitamente com uma mensagem de erro (`ArgumentException("Não é possível combinar '--novo-jogo' e '--continuar' na mesma execução.")`, já capturável pelo `try/catch` existente), em vez de silenciosamente escolher uma das duas com base na ordem dos tokens.
- Teste sugerido: teste que roda `Program.Main` com ambas as flags presentes (nas duas ordens) e confirma que o processo rejeita com mensagem clara, em vez de silenciosamente escolher um modo.

## Cenários Testados (sem bugs)

- `dotnet build FutSimulator.sln`: compilação limpa, **0 erros, 0 avisos**.
- `dotnet test tests/Tests.csproj` (suíte completa, foreground): **1324/1325 aprovados** na primeira rodada — a única falha foi `PerformanceBenchmarkTests.Benchmark_RodadaDe10Partidas_Sequencial_MedeTempoTotal` (5061ms vs orçamento NFR-01 de 5000ms). Reexecutado **isolado** (`--filter FullyQualifiedName~PerformanceBenchmarkTests`): **3/3 aprovados**, folga confortável. Confirmado como flakiness de timing sob carga concorrente da suíte completa (mesma natureza já documentada em `iteration_10.md` para uma execução anterior a 5470ms) — não é regressão introduzida por esta correção; nenhuma lógica de domínio envolvida.
- Bug 1 do v2 (exceções cruas) — cenários que **funcionam corretamente** após a correção:
  - Save inexistente (`FileNotFoundException`): mensagem amigável + `ExitCode = 1`, sem stack trace.
  - Save cujo caminho é um **diretório** em vez de arquivo: `File.Exists` retorna `false` para diretórios em .NET, então cai no mesmo caminho de `FileNotFoundException` — mensagem amigável (levemente enganosa, "não encontrado" quando na verdade existe como diretório, mas não é um crash) + `ExitCode = 1`.
  - Diretório de dados com **permissão de leitura negada** (`chmod 000` em `clubes.json`): `UnauthorizedAccessException` interna a `ClubeLoader.Load` é capturada ali mesmo (`catch (Exception ex)` genérico ao redor de `File.ReadAllText`/`JsonDocument.Parse`) e convertida em `Result` de falha → `WorldLoader` propaga como `InvalidOperationException` em `CompositionRoot` → capturada por `Program.Main`. Mensagem amigável, sem stack trace.
  - Draft sem candidatos suficientes (`InvalidOperationException`, RF-11): mensagem amigável + `ExitCode = 1`, confirmado tanto por teste automatizado quanto manualmente.
  - `--continuar` sem valor seguinte (`ArgumentException`): mensagem amigável + `ExitCode = 1`.
  - JSON de save **sintaticamente válido mas de shape/tipo errado** (ex.: arquivo contendo apenas `1`): capturado corretamente, pois `JsonElement.GetProperty` sobre tipo incompatível lança `InvalidOperationException` (já no filtro) — apenas o caso de sintaxe JSON quebrada (Bug 1 acima) escapa.
- Bug 2 do v2 (parsing de argumentos) — cenários que **funcionam corretamente**:
  - `--continuar <save> <dadosDir>` (flag antes do posicional): `dadosDir` resolvido corretamente.
  - `<dadosDir> --continuar <save>` (ordem original): resolvido corretamente.
  - `--continuar` ausente de valor: erro claro (`ArgumentException`), não um índice fora do array.
- Bug 3 do v2 (dataset de produção) — cenários que **funcionam corretamente**:
  - Contagens do dataset (`src/App/Dados/`) internamente consistentes: 20 clubes, 1500 jogadores (150 por uma das 10 posições × 10 = 1500, 70-80 jogadores por clube), todos os `clubeOrigem` de `jogadores.json` referenciam um `id` existente em `clubes.json`, `competition_configs.json` soma `numeroParticipantes` (8+8+4=20) exatamente igual ao total de clubes.
  - `dotnet run --project src/App -- --novo-jogo` (sem nenhum argumento extra) a partir de um **diretório de trabalho diferente** (`cd /tmp`, executando o `App.dll` por caminho absoluto): resolve `Dados/` via `AppContext.BaseDirectory` (não via `cwd`), carrega o mundo e chega à tela de Seleção de Clube — confirma que a resolução do dataset padrão é robusta ao diretório de execução.
  - `App.csproj`: `<Content Include="Dados\**\*.json" CopyToOutputDirectory="PreserveNewest">` de fato copia os 4 arquivos JSON para `bin/Debug/net8.0/Dados/` — confirmado por inspeção direta do diretório de saída após `dotnet build`.
- `tests/App/ProgramSmokeTests.cs`: os 4 testes (1 pré-existente atualizado + 3 novos) cobrem corretamente os cenários que motivaram sua criação (caminho feliz completo, save inexistente com mensagem amigável, ordem invertida de argumentos, Draft sem candidatos, dataset padrão sem argumentos extras) — mas nenhum cobre o cenário de save com JSON sintaticamente inválido (Bug 1 acima), que é exatamente o tipo de lacuna que uma suíte só de caminhos "felizes"/"tristes conhecidos" tende a deixar passar.
- Varredura geral do diff (`git diff --stat`): 4 arquivos modificados (`iteration_10.md`, `App.csproj`, `Program.cs`, `ProgramSmokeTests.cs`) + `Dados/` novo — nenhuma alteração fora do escopo dos Bugs 1/2/3 identificada; nenhuma remoção de teste existente, nenhuma mudança de assinatura pública de `CompositionRoot`/`AppHost` que pudesse quebrar `Presentation.Text`.

## 📢 Sinalização ao CTO

**Padrão sistêmico identificado (relevante para o Bug 1 acima):** a estratégia de tratamento de exceção adotada em `Program.Main` — uma whitelist fechada de tipos conhecidos (`InvalidOperationException or FileNotFoundException or ArgumentException`) — é estruturalmente frágil a qualquer caminho de código do domínio que, no futuro (ou já hoje, como demonstrado pelo Bug 1), lance um tipo de exceção "esperável em uso normal" que não esteja nessa lista exata. O caso encontrado (`JsonReaderException` vindo de dentro de `SeasonLoadService`, uma camada abaixo do que os autores da correção provavelmente inspecionaram manualmente) mostra que é fácil a intenção documentada ("cobrimos save corrompido") divergir do que o código realmente cobre, sem que nenhum teste automatizado capture a divergência — porque nenhum teste até agora exercitou JSON sintaticamente inválido, só ausência de arquivo. Recomenda-se ao CTO considerar, para este ponto de entrada específico (a única fronteira real processo-usuário do projeto), documentar como ADR uma política explícita de "boundary exception handling" — por exemplo, um tipo de exceção de domínio dedicado (`DominioException`/`FutSimulatorException`) que todos os serviços de borda (`SeasonLoadService`, `WorldLoader`, `Draft`) devem usar para encapsular qualquer falha esperável de uso normal, em vez de deixar `Program.Main` adivinhar e listar exaustivamente tipos de exceção de bibliotecas de terceiros (`System.Text.Json`, `System.IO`) que podem mudar ou se expandir a qualquer nova chamada introduzida em uma camada interna. Isso evitaria que a próxima chamada nova a `File.ReadAllText`/`JsonDocument.Parse`/`JsonSerializer.Deserialize` em qualquer lugar do domínio precise ser lembrada manualmente e adicionada à whitelist de `Program.Main`.

## Veredito Final

As três correções (Bug 1/2/3 do `bug_report_iteration_10_bug_finder_v2.md`) **resolvem substancialmente** os problemas relatados e a alegação de "1325/1325 verde" foi confirmada de forma independente (1324/1325 na primeira rodada, com a única falha comprovadamente flaky/timing e não uma regressão — 3/3 verde isolado). O relato manual do code-specialist também se confirma nos três casos descritos (save inexistente em ambas as ordens, `--novo-jogo` sem argumentos chegando ao dataset versionado, fluxo completo até "TEMPORADA ENCERRADA").

Porém, esta rodada encontrou que a correção do Bug 1 (🟠 do v2) é **incompleta em relação ao que ela mesma alega cobrir**: "save corrompido" — cenário citado explicitamente tanto no comentário XML de `Program.Main` quanto em `iteration_10.md` — na verdade só está coberto para o subcaso de JSON com schema/tipo errado (que por acaso já lança `InvalidOperationException` via `System.Text.Json`), não para o subcaso de JSON sintaticamente inválido (`JsonReaderException`, não capturado), que é o tipo de corrupção mais realista (edição manual malsucedida, gravação interrompida, disco cheio a meio de `File.WriteAllText` em uma sessão anterior). Isso reproduz literalmente o padrão original do Bug 1 do v2 (stack trace crua para o usuário final) em um caminho ainda não testado — é um novo bug (Bug 1 deste relatório, 🟠), não uma regressão de comportamento pré-existente, mas está na mesma área de código e mesma motivação da correção que acabou de ser validada.

Os Bugs 2, 3 e 4 (🟢) são achados de usabilidade/higiene não-bloqueantes: leftover de depuração commitado em teste, flags desconhecidas silenciosamente ignoradas, e flags conflitantes (`--novo-jogo` + `--continuar`) resolvidas silenciosamente por ordem de aparição em vez de erro explícito.

**Recomendação:** Bug 1 (🟠) deste relatório deve ser corrigido antes de considerar o tratamento de exceção do processo real como fechado — é a mesma classe de risco (stack trace crua ao usuário) que motivou a correção original, apenas em um caminho de código adjacente não coberto pela primeira rodada de correção nem pelos novos testes. Bugs 2-4 (🟢) podem ser triados como melhoria incremental (Sprint 11 ou "release readiness"), sem bloquear o fechamento desta correção pontual. Bug Finder recomenda, adicionalmente, que o CTO avalie a sinalização de padrão sistêmico acima (whitelist fechada de exceções na borda) antes de repetir esse padrão em outros pontos de entrada futuros (ex.: se o jogo ganhar uma segunda `Presentation` além de `Presentation.Text`).
