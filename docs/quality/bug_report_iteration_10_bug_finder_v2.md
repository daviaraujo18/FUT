# Relatório Bug Finder — Sprint 10 (Presentation.Text: Modo Texto + Input do Usuário) v2

> **Branch:** main
> **Data:** 2026-08-20
> **Commit testado:** `f8a2460` (pós-correção do Bug 1/2/3 do `bug_report_iteration_10_bug_finder_v1.md`, extração de `AppCore.csproj`, e correção de falso positivo em `CompositionRootTests.AppCsproj_ReferenciaApenasAppCoreEPresentationText`)
> **Propósito:** rodada de verificação adversarial focada exclusivamente no caminho de execução REAL do processo (`dotnet run --project src/App`), indo além do `dotnet test` (1322/1322 verdes) e do smoke test automatizado (`tests/App/ProgramSmokeTests.cs`), que só simula stdin/stdout in-process — nunca invoca o binário publicado de fato. Esta rodada não corrige nada, apenas reporta.
> **Nota de numeração:** confirmado que `bug_report_iteration_10_bug_finder_v2.md` não existia antes desta rodada (só havia `v1`) — nomeado `v2` por não haver v2 anterior a preservar.

## Resumo

| Métrica | Valor |
|---------|-------|
| Total de cenários testados | 9 |
| Bugs encontrados | 4 |
| 🔴 Crítico | 0 |
| 🟠 Alto | 1 |
| 🟡 Médio | 2 |
| 🟢 Baixo | 1 |
| ⚪ Info | 0 |

## Bugs por Severidade

## Bug 1 — Processo real não tem NENHUM handler de exceção de nível superior; qualquer falha de domínio no fluxo real (não apenas EOF) derruba o processo com stack trace cru para o usuário final

- Severidade: 🟠 Alto
- RF/RN violado: RF-23/RF-24/RF-25 (robustez do ponto de entrada), generaliza o Bug 4 🟢 do `bug_report_iteration_10_bug_finder_v1.md` (que só cobria EOF de stdin)
- Passos:
  1. Rodar o binário real: `dotnet src/App/bin/Debug/net8.0/App.dll --novo-jogo <dir-com-dados-cujo-pool-de-Draft-é-insuficiente>` com stdin scriptado escolhendo sempre o índice `0`.
  2. Observar a saída quando o Draft esgota candidatos de uma posição para um clube que não o do usuário (cenário realista: qualquer conjunto de dados de produção com um pool de jogadores desbalanceado por posição/clube pode disparar isso, não é exclusivo de dados de teste).
  3. Separadamente, rodar `dotnet src/App/bin/Debug/net8.0/App.dll <dados-válidos> --continuar <caminho-de-save-inexistente>` (ordem de argumentos correta — dados antes de `--continuar`, ver Bug 2).
  4. Observar a saída.
- Atual: em ambos os casos o processo real termina com **`Unhandled exception`** e uma stack trace .NET completa impressa em `stderr`, sem nenhuma mensagem amigável:
  - Caso 1: `System.InvalidOperationException: Falha ao executar o Draft (RF-11): Nenhum candidato disponível para o clube River Plate no slot 8 (Meia).` — propagada de `SelecaoDeClubeConsole.IniciarFluxoDeTemporada` até `Program.Main` sem nenhum `try`/`catch`.
  - Caso 2: `System.IO.FileNotFoundException: Arquivo de save não encontrado: '...'.` — propagada de `SeasonLoadService.Carregar` → `CompositionRoot.CarregarERetomar` → `Program.Main`, também sem captura. Confirmado (não é achado novo em si, mas confirmado via processo real pela primeira vez) por `tests/App/ProgramSmokeTests.cs::Main_Continuar_CaminhoInvalido_NaoAcionaOMenuESinalizaFalha`, cujo próprio comentário documenta que esse comportamento é "mantém comportamento pré-existente" — ou seja, a equipe já sabe que a exceção crua propaga e aceitou isso como comportamento atual, não como decisão de design documentada em `iteration_10.md`/ADR.
  - `grep` confirma: não existe nenhum `try`/`catch` em `src/App/Program.cs` nem em `src/Presentation.Text/SeasonLoopConsole.cs` envolvendo qualquer chamada real de fluxo (Draft, Team Setup, `CompositionRoot.CarregarERetomar`, `CompositionRoot.Salvar`, `ConsoleUserInput.EscolherIndice`).
- Esperado: o ponto de entrada real (`Program.Main`) deveria capturar exceções de domínio esperáveis em uso normal (save ausente/corrompido, Draft sem candidatos suficientes, EOF de stdin — Bug 4 do v1) e converter em uma mensagem de encerramento amigável (ex.: `"Não foi possível carregar o save informado: <motivo>. Encerrando."`), preservando o `stderr` cru apenas para exceções verdadeiramente inesperadas (bugs de programação).
- Teste sugerido: teste que invoca `Program.Main` real (fora de processo, via `Process.Start` no binário publicado, para não mascarar o comportamento de saída do processo) com um save inexistente e confirma um código de saída não-zero controlado + mensagem amigável em `stdout`/`stderr`, nunca uma stack trace .NET crua. Idem para Draft sem candidatos.

## Bug 2 — `ObterDadosDir` interpreta erroneamente o valor de `--continuar`/`--save` como o diretório de dados quando ele aparece antes do diretório de dados posicional na linha de comando

- Severidade: 🟡 Médio
- RF/RN violado: RF-23/RF-24 (interpretação de argumentos de linha de comando)
- Passos:
  1. Rodar `dotnet src/App/bin/Debug/net8.0/App.dll --continuar /caminho/qualquer/save.json /caminho/real/dos/dados` (ordem: opção com valor ANTES do argumento posicional de dados).
  2. Observar a mensagem de erro.
- Atual: `ObterDadosDir` (`src/App/Program.cs`) faz `args.FirstOrDefault(a => !a.StartsWith("--"))` — isso não sabe distinguir um argumento posicional real de um valor que pertence à opção anterior (`--continuar <valor>`/`--save <valor>`). No exemplo acima, o primeiro token sem `--` é `/caminho/qualquer/save.json` (o VALOR de `--continuar`), não `/caminho/real/dos/dados`. O processo então procura `clubes.json` dentro de `/caminho/qualquer/` (tratado como diretório de dados) e falha com `"Dados do mundo não encontrados em '/caminho/qualquer/save.json'"` — uma mensagem de erro enganosa, já que o problema real é a ordem dos argumentos, não a ausência de dados. Confirmado experimentalmente: com a mesma dupla de argumentos em ordem inversa (`<dados> --continuar <save>`), o comportamento muda (o dados dir é resolvido corretamente e a falha passa a ser a esperada, `FileNotFoundException` do save). O próprio `tests/App/ProgramSmokeTests.cs::Main_Continuar_CaminhoInvalido_NaoAcionaOMenuESinalizaFalha` documenta essa fragilidade em comentário ("dadosDir vem antes de '--continuar': ObterDadosDir usa o primeiro argumento posicional... a ordem evita que o caminho do save seja confundido com o diretório de dados") — ou seja, o time já identificou o comportamento mas o tratou como uma restrição de uso a ser respeitada pelo teste, não como um bug de parsing a corrigir.
- Esperado: `ObterDadosDir` deveria excluir explicitamente os tokens que são valores de `--continuar`/`--save` (mesmo padrão que `ObterCaminhoDeSave`/`InterpretarModo` já usam para localizar seus próprios valores) antes de escolher o primeiro posicional restante — tornando o parser robusto à ordem dos argumentos, ou, alternativamente, documentar explicitamente a ordem exigida na mensagem de uso/`--help` (hoje inexistente) e validar/rejeitar com um erro claro quando a ordem incorreta é detectada, em vez de silenciosamente interpretar o argumento errado.
- Teste sugerido: teste parametrizado que roda `InterpretarModo`/`ObterDadosDir` com as duas ordens possíveis de `--continuar <valor> <dadosDir>` vs `<dadosDir> --continuar <valor>` e confirma que ambas resolvem o mesmo diretório de dados — hoje só a ordem "seguranca" é exercitada (indiretamente) pelo smoke test.

## Bug 3 — Nenhum dataset de produção (`Dados/clubes.json` etc.) existe no repositório; `dotnet run --project src/App -- --novo-jogo` sem argumentos extras nunca chega a nenhuma tela interativa

- Severidade: 🟡 Médio
- RF/RN violado: RF-23 (usabilidade do ponto de entrada real para um usuário final), débito herdado e já registrado desde a Tarefa 8.12 (`iteration_8.md`: "nenhum dado de produção real foi adicionado nesta tarefa (fora de escopo)")
- Passos:
  1. Rodar exatamente o comando que um usuário real executaria, sem argumentos extras: `dotnet run --project src/App -- --novo-jogo`.
  2. Observar a saída.
- Atual: `Console.WriteLine("Fut Simulator — temporada iniciada."); ... Console.WriteLine($"Dados do mundo não encontrados em '.../bin/Debug/net8.0/Dados' — encerrando."); return;` — o processo termina imediatamente, sem erro não tratado (esse caminho está corretamente protegido por `File.Exists`), mas também sem qualquer tela interativa. Busca confirmada em todo o repositório (`find . -iname "*.json" | grep -v obj | grep -v bin | grep -v Fixtures`): não existe nenhum arquivo `clubes.json`/`jogadores.json`/`estadios.json`/`competition_configs.json` de produção fora de `tests/Fixtures/` (dimensionado só para testes unitários, 22 clubes — insuficiente até para os `NumeroParticipantes` reais de `competition_configs.json` de produção, que não existe). Ou seja: mesmo com o Bug 1 do v1 corrigido (ciclo de projeto resolvido, `Program.Main` de fato aciona o fluxo real), **nenhum usuário consegue hoje rodar `dotnet run --project src/App -- --novo-jogo` sem argumentos extras e chegar a qualquer tela**, porque não há dataset padrão para carregar. Esta é uma condição pré-existente (não introduzida pela Sprint 10) e já estava implicitamente aceita como fora de escopo desde a Tarefa 8.12 — mas nenhuma sprint desde então (8, 9, 10) fechou esse gap, e a Sprint 10 é justamente a sprint que "torna o loop real utilizável por um usuário", o que na prática ainda depende de o usuário fornecer manualmente um diretório de dados válido e completo (>= 116 clubes para as configs reais de produção 20+64+32) — não documentado em nenhum `README`/`--help`.
- Esperado: no mínimo, `Program.cs` deveria expor uma mensagem de uso clara (`--help` ou a própria mensagem de "dados não encontrados") explicando que um diretório de dados válido deve ser passado como argumento posicional, com um exemplo de comando completo — e idealmente a Sprint 10 (ou uma sprint dedicada a "release readiness") deveria gerar/versionar um dataset mínimo de produção real, para que a alegação "primeiro consumidor real que efetivamente pausa entre rodadas, salva sob demanda e retoma de um save" seja verificável por qualquer pessoa apenas clonando o repositório e rodando o comando documentado.
- Teste sugerido: não é testável por xUnit (é uma lacuna de dataset/documentação, não de código) — sugerido como item de checklist de release/CTO, não como teste automatizado.

## Bug 4 — `tests/App/ProgramSmokeTests.cs` cobre apenas o caminho feliz de `--novo-jogo` até o primeiro menu; não exercita `--continuar` com save válido, múltiplas rodadas do laço, nem o binário publicado fora de processo

- Severidade: 🟢 Baixo
- RF/RN violado: cobertura de teste do caminho crítico (RF-23/24/25)
- Passos:
  1. Ler `Main_NovoJogo_AcionaOFluxoRealETrasOMenuDoLacoDeTemporada` — confirma apenas que as strings `"Fut Simulator"`, `"Mundo carregado"`, `"Draft concluido"`, `"Team Setup"`, `"Escolha uma opcao:"` aparecem na saída, e ainda envolve a chamada em `catch (InvalidOperationException)` para engolir silenciosamente o EOF esperado quando a entrada cíclica de 4000 linhas se esgota (comentário do próprio teste admite isso: "Bug 4, fora do escopo desta correção").
  2. Ler `Main_Continuar_CaminhoInvalido_NaoAcionaOMenuESinalizaFalha` — confirma apenas que uma exceção genérica (`Assert.ThrowsAny<Exception>`) é lançada para um save inexistente; não testa `--continuar` com um save VÁLIDO (o caminho mais comum de uso real do modo retomada), nem confirma que o laço real prossegue corretamente a partir do estado salvo.
  3. Confirmar (via `Console.SetIn`/`Console.SetOut`) que ambos os testes rodam `Program.Main` in-process, nunca via `Process.Start` no binário publicado — não pegam problemas específicos de processo real (código de saída, comportamento de `stderr` vs `stdout`, argumentos via `args[]` do SO vs array C# construído em memória, timing real de I/O).
- Atual: a suíte hoje comprova que o menu aparece uma vez (fluxo feliz completo até o primeiro prompt) e que um save inexistente lança alguma exceção — mas não comprova: (a) uma rodada completa do laço (`SeasonLoopConsole.Executar` avançando pelo menos um passo real de calendário), (b) retomada de um save real gerado por uma execução anterior, (c) qualquer captura de comando de partida/narrativa/classificação/artilharia a partir do processo real, (d) o comportamento do processo publicado de fato (fora de `AppDomain`/`Console.SetIn`).
- Esperado: pelo menos um teste adicional que gera um save real (via `CompositionRoot.Salvar` ou rodando o fluxo real até "Salvar e sair"), depois invoca `Program.Main(new[] { "--continuar", caminhoDoSaveGerado, dadosDir })` e confirma que o laço retoma corretamente (menu aparece, estado da temporada bate com o salvo) — e idealmente um teste fora de processo (`Process.Start` no `App.dll` publicado) para cobrir os aspectos que só existem no processo real.
- Teste sugerido: `Main_Continuar_ComSaveValido_RetomaOLacoDoEstadoSalvo` (in-process, complementando o par de testes já existente) + um teste de integração fora de processo (categoria separada, ex. `tests/App/ProgramProcessoRealTests.cs`, possivelmente marcado como `[Trait("Category", "Integracao")]` para não rodar em todo `dotnet test` se for lento) que valida o binário publicado ponta a ponta.

## Cenários Testados (sem bugs)

- `dotnet build FutSimulator.sln`: compila com sucesso, 0 erros (35 avisos pré-existentes, nenhum novo relacionado a `AppCore`/`App`/`Presentation.Text`).
- `AppCore.csproj`/namespace `FutSimulator.App`: confirmado, via leitura de código e `grep`, que não há colisão de nomes de tipo entre `src/App/Program.cs` (único arquivo de `App`, `RootNamespace=FutSimulator.App`) e os 9 arquivos de `src/AppCore/*.cs` (mesmo `RootNamespace=FutSimulator.App`) — `Program` é o único tipo declarado em `App`, nenhum tipo homônimo em `AppCore`. Extração da Tarefa pós-Bug-1 (v1) preservou corretamente as assinaturas.
- Fluxo real `--novo-jogo` com dataset sintético válido e dimensionado corretamente (20 clubes, 150 jogadores/posição, `competition_configs` com `NumeroParticipantes` somando exatamente o total de clubes): Seleção de Clube → Draft (20 escolhas) → Team Setup (20 escolhas) → menu real (`"Escolha uma opcao:"`) alcançado com sucesso via processo real (`dotnet run`), confirmando que a correção do Bug 1 (v1) funciona de fato fora do ambiente de teste — não é um falso-positivo de `Tests.csproj`.
- `SeasonLoopConsole`/`Program.cs`: nenhuma referência a tipo `internal`/`MatchState` de `MatchEngine` fora de `EventoDePartida` (RN-06 preservado após a extração de `AppCore`).
- Cadeia de DI (L19): `CompositionRootSaveLoadTests` e a suíte completa (1322/1322) continuam verdes após a extração de `AppCore` — nenhuma regressão de fiação única detectada nesta rodada.

## Veredito Final

**O caminho real do processo agora funciona no caso feliz** — esta é a confirmação central que faltava desde o v1: rodar `dotnet run --project src/App -- --novo-jogo <dados-válidos>` com um dataset corretamente dimensionado de fato leva o usuário por Seleção de Clube → Draft → Team Setup → o menu interativo real do laço de temporada, via processo real (não apenas via `Tests.csproj`). O Bug 1 crítico do v1 está genuinamente corrigido — não é um falso-positivo de teste, foi verificado fora do ambiente de teste.

Dito isso, esta rodada encontrou que o fluxo real ainda tem lacunas de robustez que só aparecem "usando de verdade": (1) **zero tratamento de exceção em qualquer nível do processo real** — qualquer falha esperável de uso normal (save ausente, Draft sem candidatos suficientes, EOF) derruba o processo com stack trace crua, um padrão de risco maior do que o Bug 4 🟢 do v1 sugeria (não é só EOF); (2) o parser de argumentos (`ObterDadosDir`) é frágil à ordem dos tokens, silenciosamente interpretando o argumento errado em vez de falhar de forma clara; (3) **não existe nenhum dataset de produção no repositório** — mesmo com tudo corrigido, um usuário que clona o repo e roda o comando "óbvio" (`dotnet run --project src/App -- --novo-jogo`, sem argumentos extras) ainda não chega a lugar nenhum, porque falta o `Dados/` que `ObterDadosDir` espera por padrão; e (4) o smoke test automatizado, embora real e valioso (foi a correção certa sugerida pelo v1), cobre apenas o caminho feliz até o primeiro menu — não testa retomada de save válido nem uma rodada completa do laço.

Nenhum destes 4 achados é crítico isoladamente (nenhum bloqueia o caso feliz documentado), e os itens 1, 2 e 3 já eram, em graus variados, conhecidos/documentados pela própria equipe (comentários no código e em `iteration_8.md`) — mas nenhum foi formalmente registrado como débito rastreável específico da Sprint 10/11 até este relatório. Recomenda-se: Bug 1 (🟠) como prioridade de correção antes de qualquer "release" real do jogo (mesmo que não bloqueie o fechamento formal da Sprint 10, que já entrega o mecanismo); Bugs 2 e 3 (🟡) como itens de melhoria de usabilidade/onboarding a serem triados pelo CTO (possivelmente Sprint 11 ou uma sprint de "release readiness"); Bug 4 (🟢) como melhoria incremental de cobertura de teste, não bloqueante.
