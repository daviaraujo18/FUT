# Iteration 10 — Presentation.Text: Modo Texto + Input do Usuário

> Status: 📋 Planejada | Período: 2 semanas | Dependências: Sprint 9 (`SeasonLoopOrquestrador.ExecutarTemporadaCompleta`, `ResumoDeTemporada`, `RelatorioDebugTemporada`, `SeasonRankingJogadores`, `EstatisticaClubeTemporada`, `IniciarNovaTemporada` — RF-01), Sprint 8 (`Persistence.SeasonSaveService`/`SeasonLoadService`, `PodeSalvar`), Sprint 6 (`EventLogFormatter`, `IEventBus`)
> Stack: C#/.NET 8, xUnit, IEventBus (ADR-007), IRandomEngine (ADR-006), Persistência JSON versionada (ADR-003)

## Desenvolvedores

| Dev | Perfil | Foco |
|-----|--------|------|
| Dev 1 | Full-stack .NET | Toda a Sprint 10 |

> Mantida a composição de time único das Sprints 4-9 (Dev 1, full-stack .NET), por continuidade de contexto sobre toda a base de domínio (`App`, `Persistence`, `Stats`, `Debug`) que a primeira camada de apresentação consome diretamente.

## Objetivo

Entregar a primeira camada de apresentação do jogo — `Presentation.Text` (console/terminal), assinante read-only do `IEventBus`, sem nenhuma lógica de simulação própria — cobrindo dois compromissos herdados como prioridade obrigatória do fechamento da Sprint 9 (`_context.md`, `iteration_9.md`, lição L17):

1. **Prioridade #1 (débito mais antigo do projeto, herdado da Tarefa 8.12):** dar ao loop de temporada seu primeiro ponto real de pausa/retomada em produção — fiar `SeasonSaveService`/`SeasonLoadService` de fato em `CompositionRoot`/`Program.cs`, com o `Presentation.Text` como o consumidor real que efetivamente decide quando pausar (entre rodadas) e retomar. Aplicando a lição L19 explicitamente: não basta o consumidor existir — é preciso confirmar, com teste, que toda a cadeia de composição (`CompositionRoot` → `AppHost` → `SeasonLoopOrquestrador` → `Presentation.Text`) compartilha as mesmas instâncias de `IEventBus`/`EstatisticaAggregator`/`DebugInspector`, nunca pares paralelos desconectados (mesma classe de bug já corrigida como BF9-13).
2. **BF9-2 (baixo esforço, recomendado cedo):** alinhar `EventLogFormatter.Formatar` ao mesmo critério de desempate canônico de `EstatisticaAggregator.EmOrdemCanonica` — é justamente este texto que `Presentation.Text` exibe a um usuário real pela primeira vez.

Além disso, entrega o **modo espectador completo** em texto: log narrativo de partida em console (via `EventLogFormatter`, já corrigido pelo item 2 acima), telas de fluxo (seleção de clube, Draft, Team Setup, Classificação, Artilharia, resumo de rodada/temporada), e velocidades de reprodução 1x/2x/4x/8x sobre o log já produzido (nunca dentro do tick da Match Engine).

## Decisão de Escopo do Sprint Planner — Opção B confirmada pelo coordenador: `IMatchCommand` fica estrutural, sem wiring real dentro do tick da Match Engine

`IMatchEngine.ExecutarPartida` (Sprints 4-6) é hoje inteiramente síncrono e atômico: recebe a configuração da partida e só retorna quando o jogo (incluindo prorrogação/pênaltis) termina por completo. Não existe nenhum ponto de injeção de comando durante a execução (nenhuma fila de comandos, nenhum modo tick-a-tick externo, nenhum callback por tick). O `implementation_plan.md` descreve RF-17 ("substituições e ajustes táticos via `IMatchCommand`, nunca escrita direta no MatchState") pressupondo um mecanismo que não existe ainda — construí-lo de fato exigiria estender a Match Engine (módulo já fechado e estável desde a Sprint 6) com um modo pausável/tick-a-tick que aceite comandos externos entre ticks, sem violar RN-06 (só a Match Engine muta o `MatchState`) nem RN-07/08 (engine única, mesmo código assistido/não-assistido) — uma extensão arquitetural real, não um "consumidor a mais" como os das Sprints 7-9.

**Decisão confirmada pelo coordenador (Opção B, escopo reduzido):**

1. Sprint 10 entrega o modo texto **espectador** completo: narrativa em console via `EventLogFormatter` (já corrigido, item BF9-2), telas de fluxo (Draft/Team Setup/Classificação/Artilharia/Resumo), velocidades 1x/2x/4x/8x sobre o log já pronto (RF-16, NFR-03), e o loop de temporada pausável **entre partidas/rodadas** com save/load real (prioridade #1).
2. `IMatchCommand` é definido e testado nesta sprint como **contrato estrutural** (tipo de comando — substituição, ajuste tático — e ponto de validação/serialização), mas **sem** nenhum wiring real dentro do tick da Match Engine: nenhum jogador poderá de fato fazer uma substituição em tempo real durante uma partida em execução nesta sprint.
3. A interatividade durante a partida (substituição/ajuste tático em tempo real, exigindo o mecanismo pausável/tick-a-tick da Match Engine) é registrada explicitamente como **débito para a Sprint 11**, que já precisará do mesmo mecanismo para a visualização 2D assistida (MonoGame) — evita construir a extensão duas vezes.

Esta decisão está registrada aqui e será propagada ao `_context.md` ao final da sprint pelo processo padrão de sumarização, para que o `sprint-planner` da Sprint 11 já chegue informado sem nova investigação.

## Requisitos Cobertos

- **RFs:** RF-11 (fluxo de escolha do Draft em texto), RF-14 (ajuste pré-partida em texto), RF-16 (assistir/simular em texto, velocidades), RF-17 (estrutural — `IMatchCommand` definido, sem wiring real de tempo real — ver decisão de escopo acima), RF-23/24/25 (save/load real fiado em produção pela primeira vez)
- **RNs:** RN-06 (Presentation nunca escreve no MatchState — reforçado por `IMatchCommand` ser um contrato de intenção, nunca acesso direto), RN-26 (input do usuário só via comando validado, nunca mutação direta)
- **NFRs:** NFR-03 (velocidades de reprodução), NFR-06/07 (modularidade — Presentation como assinante read-only, plugável)

## Decisão de Priorização do Sprint Planner — Ordem Save/Load Real → BF9-2 → Espectador/Fluxo → IMatchCommand Estrutural → Fechamento

O `implementation_plan.md` descreve o escopo macro da Sprint 10 como um bloco único. Este documento o decompõe em cinco grupos sequenciais por dependência real e por prioridade herdada:

1. **Pausa/Retomada Real do Loop + Save/Load em Produção** (Tarefas 10.1-10.4): fiar `SeasonSaveService`/`SeasonLoadService` de fato em `CompositionRoot`/`Program.cs`/`AppHost`, com um laço de execução do `Presentation.Text` que efetivamente pausa entre rodadas, salva sob demanda e retoma de um save — prioridade obrigatória #1, herdada da Tarefa 8.12. Vem primeiro porque é a maior dívida do projeto e porque as telas de fluxo (Grupo 3) precisam de um laço de execução pausável para terem onde se encaixar.
2. **BF9-2 — Desempate Canônico do `EventLogFormatter`** (Tarefa 10.5): correção pontual e isolada em `Debug`, de baixo esforço — tratada cedo porque é o texto que os Grupos 3/4 vão exibir ao usuário. Não depende do Grupo 1, mas é sequenciada logo depois por ser rápida e por evitar retrabalho de telas que já consomem o formatter.
3. **Modo Espectador e Telas de Fluxo** (Tarefas 10.6-10.11): narrativa de partida, seleção de clube, telas de Draft/Team Setup/Classificação/Artilharia/Resumo — depende do Grupo 1 (laço pausável) e do Grupo 2 (formatter corrigido).
4. **Velocidades de Reprodução** (Tarefa 10.12): 1x/2x/4x/8x sobre o log já pronto — depende do Grupo 3 (narrativa de partida existir para ter o que acelerar/desacelerar).
5. **`IMatchCommand` Estrutural e Fechamento** (Tarefas 10.13-10.15): contrato de comando definido e testado (sem wiring real, ver decisão de escopo), testes de encapsulamento/isolamento por `MatchId` do novo consumidor (L15/ADR-009), e suíte de regressão final.

Este sequenciamento é o caminho crítico da sprint (ver seção "Caminho Crítico").

## Backlog

### [PAUSA/RETOMADA REAL DO LOOP + SAVE/LOAD EM PRODUÇÃO]

#### Tarefa 10.1 — `SeasonLoopOrquestrador`: Ponto Real de Pausa Entre Rodadas (Execução Incremental)

- **User Story:** Como **desenvolvedor**, quero que o loop de temporada exponha um método que executa **exatamente um passo** (uma rodada de um dos três torneios, seguindo o mesmo critério de intercalação já usado por `ExecutarTemporadaCompleta`), em vez de apenas o método atômico que roda a temporada inteira de uma vez, para que `Presentation.Text` possa pausar entre rodadas sem precisar reimplementar a lógica de progressão do calendário.
- **Rastreabilidade:** RF-07, RF-23, NFR-08
- **Estimativa:** **G** (5 pontos) | Atribuição: Dev 1
- **Dependências:** Sprint 8 (Tarefa 8.4 — `ExecutarProximaRodadaBrasileirao`/`ExecutarProximaEtapaCopaDoBrasil`/`ExecutarProximaEtapaLibertadores`, já `private`, mesma lógica de ciclo fixo Brasileirão → Copa do Brasil → Libertadores)
- **Critérios de Aceite:**
  - [x] Novo método público `ExecutarProximoPasso(...)` (mesma assinatura de dependências de `ExecutarTemporadaCompleta`, sem os loops `do/while`) executa **um único ciclo** de tentativa nos três torneios (mesma ordem fixa já documentada — Brasileirão, Copa do Brasil, Libertadores) e retorna um resultado explícito indicando: qual(is) torneio(s) progrediram neste passo, se a temporada como um todo já está completa (`SeasonCalendario.TemporadaCompleta`), e se o encerramento (campeões, `Resumo`, `RelatorioDebug`) já foi processado — reaproveitando 100% das três funções privadas `ExecutarProximaRodadaBrasileirao`/`ExecutarProximaEtapaCopaDoBrasil`/`ExecutarProximaEtapaLibertadores` já existentes (Tarefa 8.4), sem duplicar nenhuma lógica de ciclo/cursor.
  - [x] `ExecutarTemporadaCompleta` é refatorado internamente para chamar `ExecutarProximoPasso` em loop até `TemporadaCompleta` (nunca duplicando a lógica de progressão em dois lugares) — comportamento observável de `ExecutarTemporadaCompleta` permanece idêntico ao já testado nas Sprints 8/9 (nenhuma regressão).
  - [x] `PodeSalvar` (Tarefa 8.12) continua `false` apenas durante a execução de uma rodada dentro de `ExecutarProximoPasso`, e `true` imediatamente após o passo retornar — mesmo contrato já usado por `SeasonSaveService`.
  - [x] Testes: `ExecutarProximoPasso` chamado repetidamente até `TemporadaCompleta` produz exatamente o mesmo resultado final (campeões, classificação, `Resumo`) que uma chamada única a `ExecutarTemporadaCompleta` com os mesmos parâmetros/seed (equivalência estrutural); `ExecutarTemporadaCompleta` (suíte de regressão já existente das Sprints 8/9) continua 100% verde sem alteração de asserções.
- **Arquivos envolvidos:** `App/SeasonLoopOrquestrador.cs` (estendido — novo método público + refatoração interna), `Tests/App/SeasonLoopExecucaoIncrementalTests.cs` (novo)
- **Status:** ✅ Concluída

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---------|-----------------|-----------|
  | 2026-08-15 | Leitura de `iteration_10.md` (CA completo da Tarefa 10.1), `_context.md`, `iteration_9.md` (correções pós-code-review — `CriarConjuntoFresco`, `FiacaoInicial`), `iteration_8.md` (débito original da Tarefa 8.12), `governance/lessons.md` (L16-L19) e `App/SeasonLoopOrquestrador.cs` completo (1215 linhas). Confirmado o formato exato exigido: `ExecutarProximoPasso` reaproveitando as 3 funções privadas já existentes desde a Tarefa 8.4, sem duplicar lógica de ciclo. |
  | 2026-08-15 | Implementado `ResultadoPassoExecucao` (`readonly record struct` com `BrasileiraoProgrediu`/`CopaDoBrasilProgrediu`/`LibertadoresProgrediu`/`TemporadaCompleta`/`EncerramentoProcessado`, mais a propriedade computada `AlgumTorneioProgrediu`) e `ExecutarProximoPasso` — executa um único ciclo dos três torneios na ordem fixa já documentada, e processa o encerramento (campeões, `RelatorioDebug`, `Resumo`, mesma composição já existente) na mesma chamada em que `SeasonCalendario.TemporadaCompleta` passa a `true`. `ExecutarTemporadaCompleta` refatorado para um laço fino: `do { passo = ExecutarProximoPasso(...); } while (passo.AlgumTorneioProgrediu);` seguido da mesma validação de completude que já existia. Nenhuma lógica de ciclo/cursor duplicada — a lógica de progressão passou a existir em um único lugar. |
  | 2026-08-15 | **Ajuste durante a implementação (não previsto originalmente no CA, necessário para a idempotência do "fim de fila"):** a primeira versão de `ExecutarProximoPasso` chamava `GarantirProntoParaProximaEtapa` (guarda de RN-10) incondicionalmente a cada chamada — isso quebrava tanto o laço fino de `ExecutarTemporadaCompleta` (que sempre faz uma chamada extra após a temporada completar, para confirmar que nada mais progride) quanto qualquer chamador externo que invocasse `ExecutarProximoPasso` mais uma vez após `TemporadaCompleta`, porque `Temporada.Estado` já não é mais `EmAndamento` nesse ponto (é `Encerrada`). Corrigido com uma guarda de idempotência no topo do método: quando `calendario.TemporadaCompleta` já é `true`, retorna imediatamente `ResultadoPassoExecucao` com todos os progresso `false` e `EncerramentoProcessado: false`, sem checar RN-10 nem tentar progredir. Descoberto pelos próprios testes (`InvalidOperationException` de RN-10 nas 3 primeiras execuções da suíte nova). |
  | 2026-08-15 | Criado `Tests/App/SeasonLoopExecucaoIncrementalTests.cs` (3 testes): (1) equivalência estrutural — `ExecutarProximoPasso` chamado repetidamente até `TemporadaCompleta` produz o mesmo campeão de cada torneio, o mesmo `Resumo` e a mesma classificação final do Brasileirão (pontos/saldo, por `ClubeParticipanteId`) que uma chamada única a `ExecutarTemporadaCompleta` com o mesmo seed mestre; (2) regressão explícita de `ExecutarTemporadaCompleta` pós-refatoração; (3) cenário real de pausa — executa 2 passos, para, inspeciona estado intermediário (`BrasileiraoCursor > 0`, `TemporadaCompleta = false`, `Temporada.Estado = EmAndamento`, `PodeSalvar = true`, `Resumo = null`), retoma via `ExecutarProximoPasso` em loop até completar, e confirma que uma chamada extra após o fim não progride nada nem reprocessa o encerramento. |
  | 2026-08-15 | **Correção de metodologia de teste durante a implementação:** a primeira versão do teste de equivalência construía dois contextos de Draft independentes (mesmo seed mestre) e comparava `ClubeParticipanteId` brutos entre eles — falhou, porque `ClubeParticipanteId` é um `Guid` sorteado por instância de `ClubeParticipante` (não derivado do seed), então dois `Draft`s independentes produzem sempre clubes com Ids diferentes mesmo com resultados estruturalmente equivalentes (mesma classe de armadilha já documentada em `SeasonLoopDeterminismoTests`, Sprint 8, como L14/comentário de código, mas ainda não vista nesta sessão). Corrigido adotando o mesmo padrão comprovado de `SeasonLoopDeterminismoTests` (Tarefa 8.6/9.4): os mesmos `ClubeParticipante`/`TorneiosParticipantes` são criados **uma única vez** (via `CriarParticipanteConfigurado`, sem Draft — `Temporada.AvancarParaEmAndamento()` direto) e reutilizados pelos dois caminhos comparados (atômico e incremental), cada um com sua própria `Temporada`/`SeasonCalendario`/`RandomEngine`/`IEventBus` frescos. |
  | 2026-08-15 | `dotnet build src/App/App.csproj` limpo (0 erros, 0 warnings). `dotnet test tests/Tests.csproj --filter "FullyQualifiedName~SeasonLoopExecucaoIncremental"` → 3/3 verdes. `dotnet test tests/Tests.csproj` completo → **1229/1229 verdes, 0 falhas** (1226 baseline da Sprint 9 + 3 testes novos desta tarefa), confirmando zero regressão em `ExecutarTemporadaCompleta` (headless, determinismo, benchmark, guarda de eventos vazios, save point) após a refatoração para o laço fino. Tarefa 10.1 marcada `✅ Concluída`. |

---

#### Tarefa 10.2 — Fiação Real de Save/Load em `CompositionRoot`/`Program.cs`

- **User Story:** Como **treinador**, quero poder salvar minha temporada em andamento a qualquer momento entre rodadas e retomá-la depois exatamente de onde parei, para não precisar terminar uma temporada inteira numa única sessão de jogo.
- **Rastreabilidade:** RF-23, RF-24, RF-25, NFR-08, NFR-09
- **Estimativa:** **G** (5 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefa 10.1 (`ExecutarProximoPasso`), Sprint 8 (`SeasonSaveService`/`SeasonLoadService`/`SchemaVersion`, tecnicamente prontos e testados desde a Tarefa 8.12 mas nunca chamados em produção — débito nomeado na lição L17)
- **Critérios de Aceite:**
  - [x] `CompositionRoot` ganha dois novos métodos: `Salvar(AppHost, Temporada, ..., string caminho)` (encaminha para `SeasonSaveService.Salvar` reunindo os agregados já expostos por `AppHost`/`SeasonLoopOrquestrador` — clubes, fases, classificações, estatísticas, confrontos de mata-mata, orquestração do `SeasonCalendario`, log acumulado via `EstatisticaAggregator.EventosAcumulados`, `SeasonCalendario.Records`) e `CarregarERetomar(WorldDataPaths, string caminho)` (encaminha para `SeasonLoadService.Carregar` e reconstrói um `AppHost` cujo `SeasonLoopOrquestrador` está pronto para continuar via `ExecutarProximoPasso` a partir do ponto salvo) — nenhuma lógica de serialização/reconstrução duplicada, apenas fiação (mesmo padrão de `Build`).
  - [x] `Program.cs` deixa de ser um mero placeholder de "mundo carregado": aceita um modo de execução via argumento (`--novo-jogo`/`--continuar <caminho>`) e resolve, via `CompositionRoot.Build`/`CompositionRoot.CarregarERetomar`, a sessão (jogo novo ou retomado) correspondente — nunca contendo lógica de negócio própria, apenas o ponto de entrada do processo. **Nota de escopo (não é débito de execução, ver Linha do Tempo):** a delegação final para o laço interativo real do `Presentation.Text` só é possível quando esse laço existir (Tarefa 10.3, projeto `Presentation.Text` ainda sem nenhum `.cs`, L10) — `Program.cs` já monta a sessão certa e deixa marcado, em comentário XML doc e no código, exatamente onde essa entrega se conecta.
  - [x] **Aplicação explícita de L19:** teste de integração confirma que o `IEventBus`/`EstatisticaAggregator`/`DebugInspector` usados por `CompositionRoot.CarregarERetomar` para reconstruir a execução são os MESMOS expostos pelo `AppHost`/`SeasonLoopOrquestrador` retornado (nunca um par paralelo desconectado criado à parte durante o load) — mesma classe de verificação já usada para corrigir BF9-13, agora estendida ao caminho de load.
  - [x] Testes: salvar após um `ExecutarProximoPasso` e carregar em seguida produz um `SeasonLoopOrquestrador`/`AppHost` que, ao continuar via `ExecutarProximoPasso`/`ExecutarProximoPasso` até `TemporadaCompleta`, produz exatamente o mesmo resultado final (campeões, classificação, `SeasonRecords`) que rodar a mesma temporada sem interrupção do início ao fim (mesmo padrão de equivalência já usado em `SaveLoadContinuacaoTests`, Sprint 8/9 — reaproveitado, não duplicado); tentativa de save durante uma rodada em execução (`PodeSalvar = false`) lança a mesma `InvalidOperationException` já garantida por `SeasonSaveService` (NFR-08); carregar um save com `schemaVersion` incompatível propaga a mesma exceção explícita já garantida por `SeasonLoadService` (RF-24).
- **Arquivos envolvidos:** `App/CompositionRoot.cs` (estendido), `App/Program.cs` (reescrito), `App/TemporadaCarregada.cs` (novo), `Persistence/SeasonSaveService.cs` (estendido — `ParaSnapshotDeRecords`), `Persistence/SeasonLoadService.cs` (estendido — `ReconstruirRecords`), `Tests/App/CompositionRootSaveLoadTests.cs` (novo)
- **Status:** ✅ Concluída

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---------|-----------------|-----------|
  | 2026-08-17 | Leitura de `iteration_10.md` (CA completo da Tarefa 10.2, incluindo o restante da Sprint 10 para contexto de escopo), `_context.md`, `iteration_9.md` (correção pós-code-review — `SeasonSaveService.Salvar` com `eventosAcumulados`/`records` obrigatórios), `governance/lessons.md` (L16-L19, com foco em L17/L19), `App/SeasonLoopOrquestrador.cs` completo (`ExecutarProximoPasso`/`CriarConjuntoFresco`/`IniciarNovaTemporada`/`PodeSalvar`), `App/CompositionRoot.cs`/`AppHost.cs`/`Program.cs`, `Persistence/SeasonSaveService.cs`/`SeasonLoadService.cs`/`SeasonSnapshot.cs`. Confirmado que `SeasonCalendario.ReconstruirDeSnapshot`/`ObterTodasAsFases`/`ObterTodosOsConfrontosMataMata`/`ParaOrquestracaoSnapshot` (correção pós-Sprint 8) já existem prontos em `App/SeasonCalendario.cs` — a fiação real precisa apenas compô-los, nunca duplicá-los. |
  | 2026-08-17 | Investigado como `Temporada.Seed` (persistido em `TemporadaSnapshot`) permite reconstruir o `IRandomEngine` mestre pós-load sem quebrar o determinismo: `RandomEngine.Derive(contextKey)` é comprovadamente puro (HMACSHA256 sobre `_seed` + `contextKey`, nunca consome `_random.Next()`, RN-30) — reconstruir `new RandomEngine((int)temporada.Seed)` após o load é suficiente para que toda derivação futura de `matchSeed` (ADR-006/009) continue idêntica à de uma execução sem interrupção, sem precisar persistir o estado de draws já consumidos. |
  | 2026-08-17 | Implementado `App/CompositionRoot.cs`: extraído `MontarAppHost` (única fonte da fiação de `AppHost`, antes só em `Build`, agora compartilhada por `Build` e pelo novo `CarregarERetomar` — mesma disciplina de fonte única já aplicada por `SeasonLoopOrquestrador.CriarConjuntoFresco`); `Salvar(AppHost, Temporada, SeasonCalendario, clubesParticipantes, caminho)` reúne os agregados já expostos por `AppHost`/`SeasonCalendario` e encaminha para `SeasonSaveService.Salvar`; `CarregarERetomar(WorldDataPaths, caminho)` carrega o mundo, chama `SeasonLoadService.Carregar`, identifica as três `CompetitionConfig` do `WorldData` pelo `FormatoCompeticao` (nunca por nome hardcoded — a fixture real usa "Copa do Brasil", com espaço, diferente do que seria um `"CopaDoBrasil"` ingênuo), reconstrói o `SeasonCalendario` via `ReconstruirDeSnapshot`, cria um trio fresco de `IEventBus`/`EstatisticaAggregator`/`DebugInspector` e republica nele todo o log de `EventoDePartida` reconstruído do save (**L19**: garante que o par `EventBus`/`EstatisticaAggregator` observado pelo `AppHost` resultante já reflete o histórico completo da temporada, nunca um acumulador vazio desconectado) antes de fiar esse trio ao `AppHost` via `MontarAppHost`. Novo `App/TemporadaCarregada.cs` (record) encapsula o resultado. |
  | 2026-08-17 | Estendido `Persistence/SeasonSaveService.cs`/`SeasonLoadService.cs` com `ParaSnapshotDeRecords`/`ReconstruirRecords` (públicos) — únicos pontos de mapeamento `SeasonRecords` ↔ `SeasonRecordsSnapshot` da solution (o primeiro via reflexão sobre os dicionários privados de acumulação incremental, mesmo padrão já usado em `ObterPlacar`; o segundo via `SeasonRecords.Restaurar`, API pública), evitando duplicar por cópia-e-cola a lógica que só existia até então dentro de `SaveLoadContinuacaoTests` (Sprint 8/9) — `CompositionRoot.Salvar`/`CarregarERetomar` os reaproveitam diretamente. |
  | 2026-08-17 | Reescrito `App/Program.cs`: interpreta `--novo-jogo`/`--continuar <caminho>` e delega para `CompositionRoot.Build`/`CompositionRoot.CarregarERetomar` conforme o modo — nenhuma lógica de negócio própria. **Ajuste de escopo em relação ao texto original do CA2** (não previsto, descoberto durante a implementação): o CA cita a delegação para "o laço interativo do `Presentation.Text` (Tarefa 10.7)", mas `Presentation.Text` continua sem nenhum `.cs` nesta sprint (reservado desde a Sprint 1, L10) e o laço interativo real é escopo explícito da **Tarefa 10.3**, não desta tarefa — implementar esse laço aqui seria sair do escopo da Tarefa 10.2 e antecipar a 10.3. `Program.cs` foi então implementado até o ponto que a Tarefa 10.2 realmente cobre (parsing de modo + montagem da sessão via `CompositionRoot`), com o ponto de conexão para a Tarefa 10.3 documentado explicitamente em XML doc e em comentários no próprio método `Main` — nunca uma lógica de laço antecipada/inventada. |
  | 2026-08-17 | Criado `Tests/App/CompositionRootSaveLoadTests.cs` (4 testes): (1) equivalência estrutural principal — 3 `ExecutarProximoPasso` seguidos de `Salvar`/`CarregarERetomar`/continuação até `TemporadaCompleta` produz exatamente os mesmos campeões (Brasileirão/Copa do Brasil/Libertadores) e a mesma classificação final do Brasileirão que uma execução sem interrupção com o mesmo seed (mesmo padrão de equivalência de `SaveLoadContinuacaoTests`, Sprint 8/9); (2) `Salvar` propaga `PodeSalvar = false` e lança `InvalidOperationException` (NFR-08); (3) `CarregarERetomar` com `schemaVersion` incompatível propaga a mesma exceção explícita de `SeasonLoadService` (RF-24); (4) L19 — `Assert.Same` (referência de objeto) confirma que `AppHost.EventBus`/`EstatisticaAggregator`/`InspectorDebug` pós-load são exatamente os mesmos de `AppHost.SeasonLoopOrquestrador`, mais uma verificação funcional (publicar um evento novo no `EventBus` exposto reflete no `EstatisticaAggregator` também exposto — prova de conexão real, não apenas conteúdo inicial coincidente). |
  | 2026-08-17 | **Bug descoberto e corrigido durante a escrita dos testes (não previsto no CA, mas essencial para a equivalência do CA4):** a primeira versão do teste principal usava `CompetitionConfig` "inventadas" à parte (`CriarConfigCopaDoBrasil`/`CriarConfigLibertadores` com `KnockoutRules`/critérios de desempate próprios, diferentes dos da fixture real) para montar `TorneiosParticipantes` antes do save — mas `CompositionRoot.CarregarERetomar` (corretamente) identifica as três competições a partir do `WorldData` REAL carregado do disco (`FormatoCompeticao`, RN-20). Como as configs usadas antes do save e depois do load divergiam (`KnockoutRules` de mata-mata diferentes), a retomada executava um mata-mata estruturalmente diferente do que a execução original teria feito — produzindo divergência real (não flaky, confirmado por 5 execuções consecutivas falhando de forma reprodutível) entre "sem interrupção" e "com interrupção". Corrigido fazendo a fixture do teste derivar suas três `CompetitionConfig` das configs REAIS de `appHost.WorldData.CompetitionConfigs` (via `with`, apenas reduzindo `NumeroParticipantes`/`NumeroRodadas` para a fixture pequena) — nunca configs paralelas inventadas. Este é exatamente o cenário real de produção (mesmo `WorldDataPaths` sempre usado para iniciar e para retomar), então a correção também documenta explicitamente essa armadilha em `CriarFixtureTresTorneios`, para qualquer teste futuro que precise da mesma composição. Confirmado com 5 execuções consecutivas 100% verdes após a correção (antes: ~4 em 5 falhavam). Descartados, durante a investigação, os fatores hipotéticos de paralelismo de rodada (`RodadaOrquestrador.ExecutarSequencial`, confirmado sequencial/determinístico) e de reconstrução do `IRandomEngine` pós-load (confirmado puro/determinístico via `RandomEngine.Derive`, testes isolados de verificação descartados ao final). |
  | 2026-08-17 | `dotnet build src/App/App.csproj`/`src/Persistence/Persistence.csproj` limpos (0 erros, 0 warnings novos). `dotnet test tests/Tests.csproj --filter "FullyQualifiedName~CompositionRootSaveLoad"` → 4/4 verdes, confirmado estável em 5 execuções consecutivas adicionais (sem flakiness). `dotnet test tests/Tests.csproj` completo → **1233/1233 verdes, 0 falhas** (1229 baseline da Tarefa 10.1 + 4 testes novos desta tarefa), confirmado em 2 execuções completas consecutivas (nenhuma regressão em nenhuma suíte pré-existente, inclusive sob a paralelização de coleções de teste do xUnit). Tarefa 10.2 marcada `✅ Concluída`. |

---

#### Tarefa 10.3 — Laço Interativo do `Presentation.Text`: Pausa Real Entre Rodadas

- **User Story:** Como **treinador**, quero que o jogo pare depois de cada rodada e me pergunte se desejo continuar, salvar ou sair, para controlar o ritmo da minha sessão de jogo em vez de assistir a temporada inteira de uma só vez sem interrupção.
- **Rastreabilidade:** RF-07, RF-23, NFR-08
- **Estimativa:** **M** (3 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefa 10.2 (save/load fiado), projeto `Presentation.Text` (reservado desde a Sprint 1, ainda sem nenhum `.cs`, mesmo padrão de `Debug.csproj`/`App.csproj` antes de suas sprints — L10)
- **Critérios de Aceite:**
  - [x] Novo laço `SeasonLoopConsole` (ou nome equivalente, em `Presentation.Text`) chama `SeasonLoopOrquestrador.ExecutarProximoPasso` repetidamente; após cada passo que efetivamente progrediu algum torneio, exibe um resumo textual da rodada (placar dos confrontos resolvidos, reaproveitando `EventLogFormatter`/dados já existentes, nunca reimplementando formatação) e apresenta um menu simples (continuar / salvar e continuar / salvar e sair / sair sem salvar).
  - [x] `Presentation.Text` nunca referencia `MatchState`/nenhum tipo `internal` de `MatchEngine` — apenas a API pública de `App`/`Stats`/`Debug`/`CompetitionSystem` (RN-06).
  - [x] Ao encerrar a temporada (`TemporadaCompleta`), o laço exibe automaticamente o resumo de fim de temporada (delegado à Tarefa 10.11, sem lógica própria de composição).
  - [x] Testes: laço simulado com uma fila de comandos de usuário fake (stub de input, mesmo padrão de `IUserInputStub` do Draft) percorre uma temporada headless reduzida até o fim sem travar; opção "salvar e sair" grava um save válido (recarregável pela Tarefa 10.2) e encerra o processo sem exceção; opção "sair sem salvar" encerra sem gravar nada em disco.
- **Arquivos envolvidos:** `Presentation.Text/SeasonLoopConsole.cs` (novo), `Presentation.Text/Presentation.Text.csproj` (ganha `ProjectReference` para `App`/`Persistence`/`Draft`/`Debug`), `App/App.csproj` (corrigido — ver Linha do Tempo), `Tests/Tests.csproj` (ganha `ProjectReference` para `Presentation.Text`), `Tests/Presentation.Text/SeasonLoopConsoleTests.cs` (novo)
- **Status:** ✅ Concluída

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---------|-----------------|-----------|
  | 2026-08-17 | Leitura de `iteration_10.md` (CA completo da Tarefa 10.3, com foco no restante do Grupo 1 — Tarefas 10.1/10.2 já concluídas), `_context.md`, `governance/lessons.md` (L16-L19), `App/SeasonLoopOrquestrador.cs`/`CompositionRoot.cs`/`AppHost.cs`/`Program.cs`/`TemporadaCarregada.cs` completos, `Debug/EventLogFormatter.cs`, `App/ResumoDeTemporada.cs`, `Tests/App/CompositionRootSaveLoadTests.cs`. Confirmado que `Presentation.Text/Presentation.Text.csproj` (projeto reservado desde a Sprint 1, L10) só referenciava `Core.csproj` até aqui — nenhum `.cs` de produção existia. |
  | 2026-08-17 | **Achado arquitetural bloqueante, sinalizado e resolvido nesta mesma tarefa (não é decisão de domínio — apenas correção de fiação de projeto, dentro do escopo explícito do CA "`Presentation.Text.csproj` ganha `ProjectReference` para `App`/`Persistence`"):** `App/App.csproj` já continha `ProjectReference` para `Presentation.Text.csproj`/`Presentation.TwoD.csproj` desde antes desta sprint — mas nenhum arquivo de `App` (`Program.cs`, `SeasonLoopOrquestrador.cs`) de fato usa nenhum tipo de `Presentation.Text` (confirmado via `grep`: as únicas ocorrências da palavra "Presentation" em `App` são comentários XML doc, não `using`/referência de tipo). Como a Tarefa 10.3 exige o sentido oposto (`Presentation.Text` → `App`, para consumir `AppHost`/`SeasonLoopOrquestrador`/`CompositionRoot`, todos tipos públicos do namespace `FutSimulator.App`), manter as duas referências simultaneamente criaria uma referência de projeto circular (`App` → `Presentation.Text` → `App`), que o `dotnet build` rejeita. Confirmado também que a Tarefa 10.2 (já concluída) nunca listou `Presentation.Text.csproj`/`Presentation.TwoD.csproj` entre seus "Arquivos envolvidos" — a referência era resquício de scaffolding da Sprint 1, nunca exercitada. **Correção:** removidas as duas `ProjectReference` não utilizadas de `App/App.csproj` (nenhum código de produção depende delas); `Program.cs` permanece inalterado (a Tarefa 10.3 não lista `Program.cs` entre seus arquivos — o wiring de `Program.Main` → `SeasonLoopConsole` fica para uma tarefa posterior que efetivamente monte o fluxo `--novo-jogo`/`--continuar` → laço interativo, já sinalizado em comentário no próprio `Program.cs` desde a Tarefa 10.2). |
  | 2026-08-17 | Implementado `Presentation.Text/SeasonLoopConsole.cs`: `Executar(AppHost, Temporada, SeasonCalendario, TorneiosParticipantes, clubesParticipantes)` chama `SeasonLoopOrquestrador.ExecutarProximoPasso` em laço até `SeasonCalendario.TemporadaCompleta`; após cada passo que progride algum torneio (`ResultadoPassoExecucao.AlgumTorneioProgrediu`) e ainda não processa o encerramento, exibe um resumo textual (flags de progresso por torneio + os eventos novos publicados no passo — diferença de contagem de `EstatisticaAggregator.EventosAcumulados` antes/depois — formatados via `EventLogFormatter.Formatar`, nunca reimplementando formatação) e captura o comando do usuário via `IUserInputStub.EscolherIndice(0, 4)`, mapeado para o novo enum `ComandoMenuLoop` (`Continuar`/`SalvarEContinuar`/`SalvarESair`/`SairSemSalvar`); "salvar" em qualquer uma das duas opções delega para `CompositionRoot.Salvar` (Tarefa 10.2, nenhuma lógica de serialização própria). Quando `ResultadoPassoExecucao.EncerramentoProcessado` é `true`, exibe um resumo mínimo de fim de temporada a partir de `SeasonLoopOrquestrador.ObterResumoDeTemporada` (Tarefa 9.9, sem recalcular nenhum campo — a tela completa/rica é escopo da Tarefa 10.11, ainda não implementada) e retorna `ResultadoExecucaoLoop.TemporadaCompleta` imediatamente, sem exibir o menu naquele último passo. RN-06: o único tipo de `MatchEngine` tocado é `EventoDePartida` (API pública de saída, já usada por `App`/`Debug`/`Stats` desde a Sprint 6/9) — nenhuma referência a `MatchState`/tipo `internal`. |
  | 2026-08-17 | Estendido `Presentation.Text/Presentation.Text.csproj` com `ProjectReference` para `Draft.csproj` (`IUserInputStub`), `Debug.csproj` (`EventLogFormatter`), `Persistence.csproj` (exigido pelo CA, ainda que `SeasonLoopConsole` só consuma `Persistence` indiretamente via `CompositionRoot.Salvar`) e `App.csproj` (`AppHost`/`SeasonLoopOrquestrador`/`CompositionRoot`/`ResumoDeTemporada`). `Tests/Tests.csproj` ganhou `ProjectReference` para `Presentation.Text.csproj`. |
  | 2026-08-17 | Criado `Tests/Presentation.Text/SeasonLoopConsoleTests.cs` (5 testes, mesmo padrão de fixture de três torneios reduzida de `CompositionRootSaveLoadTests`, Tarefa 10.2 — reaproveitada, não duplicada): (1) fila de comandos fake que sempre devolve "Continuar" (fila vazia, valor padrão 0) percorre uma temporada headless reduzida até `TemporadaCompleta`/`SeasonState.Encerrada` sem travar, com saída contendo "Rodada processada" e "TEMPORADA ENCERRADA"; (2)/(3) comando "salvar e sair" no primeiro menu grava um save válido sem lançar exceção e o save é recarregável de fato via `CompositionRoot.CarregarERetomar` (estado `EmAndamento`, calendário incompleto) — dividido em dois testes (grava+recarrega; resultado retornado); (4) comando "sair sem salvar" retorna `ResultadoExecucaoLoop.SairSemSalvar` e confirma `File.Exists(caminho) == false`; (5) comando "salvar e continuar" grava o save no meio do caminho e o laço continua sozinho (fila esgotada → padrão "Continuar") até completar a temporada. A fake `IUserInputStub` (`FilaDeComandosFake`) segue o mesmo contrato já usado pelo Draft desde a Sprint 2 — nenhuma interface de input nova criada. |
  | 2026-08-17 | `dotnet build src/Presentation.Text/Presentation.Text.csproj` e `dotnet build FutSimulator.sln` limpos (0 erros, 0 warnings novos) — confirmado que a remoção das duas `ProjectReference` de `App.csproj` não quebra nenhum outro projeto da solution (nenhum outro `.csproj`/`.cs` dependia delas). `dotnet test tests/Tests.csproj --filter "FullyQualifiedName~SeasonLoopConsole"` → 5/5 verdes. `dotnet test tests/Tests.csproj` completo → **1238/1238 verdes, 0 falhas** (1233 baseline da Tarefa 10.2 + 5 testes novos desta tarefa), confirmando zero regressão em toda a suíte pré-existente. Tarefa 10.3 marcada `✅ Concluída`. |

---

#### Tarefa 10.4 — Testes de Cadeia de DI Compartilhada (L19) Ponta a Ponta: `Program.cs` → `CompositionRoot` → `AppHost` → `SeasonLoopOrquestrador` → `Presentation.Text`

- **User Story:** Como **arquiteto**, quero um teste que comprove que, no caminho real de execução do processo (não apenas em testes isolados de cada módulo), `Presentation.Text` observa exatamente o mesmo `IEventBus`/`EstatisticaAggregator`/`DebugInspector` que o `SeasonLoopOrquestrador` está de fato usando durante a execução — inclusive após um ciclo de save/load — para nunca repetir a classe de bug já corrigida como BF9-13 (L19).
- **Rastreabilidade:** RN-06, RN-09, ADR-009
- **Estimativa:** **P** (2 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefas 10.1-10.3
- **Critérios de Aceite:**
  - [x] Teste de integração dispara o caminho real (`CompositionRoot.Build` → `SeasonLoopConsole` com stub de input → `ExecutarProximoPasso` algumas vezes → save → `CompositionRoot.CarregarERetomar` → mais alguns `ExecutarProximoPasso`) e confirma, por referência de objeto (nunca apenas por igualdade de conteúdo), que o `EventBus`/`EstatisticaAggregator`/`DebugInspector` observados por `Presentation.Text` em cada etapa são os mesmos expostos por `AppHost`/`SeasonLoopOrquestrador` naquele momento — antes e depois do ciclo de load.
  - [x] Teste de reflexão confirma que nenhum tipo novo de `Presentation.Text` desta sprint referencia tipos `internal` de `MatchEngine` (mesmo padrão de `AppEncapsulamentoTests`/`StatsEncapsulamentoTests` das Sprints 8/9).
  - [x] Testes: suíte nova, sem duplicar cobertura já existente de `CompositionRootTests` (Sprint 8) ou `RelatorioDebugTemporadaTests` (Sprint 9, isolamento por `MatchId`, L15).
- **Arquivos envolvidos:** `Tests/App/CompositionRootSaveLoadTests.cs` (estendido), `Tests/Presentation.Text/PresentationTextEncapsulamentoTests.cs` (novo)
- **Status:** ✅ Concluída

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---------|-----------------|-----------|
  | 2026-08-17 | Leitura de `iteration_10.md` (CA completo da Tarefa 10.4, com foco no restante do Grupo 1 — Tarefas 10.1-10.3 já concluídas), `_context.md`, `governance/lessons.md` (L17/L19 na íntegra), `iteration_8.md` (débito original da Tarefa 8.12), `App/SeasonLoopOrquestrador.cs`/`CompositionRoot.cs`/`AppHost.cs` completos, `Presentation.Text/SeasonLoopConsole.cs`, `Tests/App/CompositionRootSaveLoadTests.cs`, `Tests/App/AppEncapsulamentoTests.cs` (padrão de detector de reflexão a reaproveitar), `Tests/Presentation.Text/SeasonLoopConsoleTests.cs`. Confirmado que a Tarefa 10.2 já cobre L19 diretamente sobre `SeasonLoopOrquestrador`/`ExecutarProximoPasso` (sem passar por `Presentation.Text`) e que a Tarefa 10.4 precisa estender essa cobertura especificamente através do consumidor real (`SeasonLoopConsole`), nunca duplicando o teste já existente. |
  | 2026-08-17 | Estendido `Tests/App/CompositionRootSaveLoadTests.cs` com o teste `CadeiaDeDIPontaAPonta_ComPresentationText_ObservaAsMesmasInstanciasAntesEDepoisDoLoad`: dispara o caminho real — `CompositionRoot.Build` → `SeasonLoopConsole` (com `FilaDeComandosFake`, mesmo contrato de `IUserInputStub` já usado pela Tarefa 10.3, reimplementado localmente por ser privado ao arquivo original) executando `ExecutarProximoPasso` até o primeiro passo progredir e emitindo o comando "salvar e sair" → `CompositionRoot.CarregarERetomar` → novo `SeasonLoopConsole` continuando via "continuar" até `TemporadaCompleta` — com `Assert.Same` em cada etapa (antes do primeiro passo, logo após o save, logo após o load, e ao final da continuação) confirmando que `AppHost.EventBus`/`EstatisticaAggregator`/`InspectorDebug` observados através do laço de `Presentation.Text` são sempre os mesmos expostos por `SeasonLoopOrquestrador` — nunca um par paralelo criado internamente pelo laço de menu, e nunca reaproveitando o trio da execução anterior ao save (`Assert.NotSame` confirmando o trio fresco pós-load, conforme já documentado em `CriarConjuntoFresco`). |
  | 2026-08-17 | Criado `Tests/Presentation.Text/PresentationTextEncapsulamentoTests.cs` (3 testes): reaproveita, por cópia integral (mesmo padrão já usado entre `EncapsulamentoTests`/`StatsEncapsulamentoTests`/`CompetitionSystemEncapsulamentoTests`/`PersistenceEncapsulamentoTests`/`AppEncapsulamentoTests`, nunca abstraído em um helper compartilhado — decisão de design já estabelecida desde a Sprint 6), o mesmo detector de reflexão para varrer o assembly `Presentation.Text`: (1) nenhum tipo público referencia nenhum tipo `internal` de `MatchEngine`; (2) `MatchState` especificamente não é alcançável por nenhum tipo público; (3) controle negativo confirmando que o detector de fato acusaria uma violação proposital, caso existisse. Cobre os únicos tipos públicos de `Presentation.Text` até aqui (`SeasonLoopConsole`, `ComandoMenuLoop`, `ResultadoExecucaoLoop` — Tarefa 10.3), varredura de assembly automaticamente estende a cobertura a qualquer tipo novo futuro sem exigir manutenção do teste. |
  | 2026-08-17 | `dotnet build tests/Tests.csproj` limpo (0 erros, mesmos warnings pré-existentes, nenhum novo). `dotnet test tests/Tests.csproj --filter "FullyQualifiedName~CompositionRootSaveLoad\|FullyQualifiedName~PresentationTextEncapsulamento"` → 8/8 verdes (5 já existentes da Tarefa 10.2 + 3 novos de encapsulamento). `dotnet test tests/Tests.csproj` completo → **1242/1242 verdes, 0 falhas** (1238 baseline da Tarefa 10.3 + 4 testes novos desta tarefa: 1 de cadeia de DI ponta a ponta + 3 de encapsulamento), confirmando zero regressão em toda a suíte pré-existente. Tarefa 10.4 marcada `✅ Concluída`. |
  | 2026-08-17 | **Nota de fechamento de grupo `[PAUSA/RETOMADA REAL DO LOOP + SAVE/LOAD EM PRODUÇÃO]` (Tarefas 10.1-10.4):** com esta tarefa, o débito mais antigo do projeto (nomeado na Tarefa 8.12, Sprint 8, e mantido em aberto durante toda a Sprint 9 — L17) está **formalmente resolvido**: `SeasonLoopOrquestrador` expõe um ponto real de pausa incremental (`ExecutarProximoPasso`, Tarefa 10.1); `CompositionRoot`/`Program.cs` fiam `SeasonSaveService`/`SeasonLoadService` de fato em produção (Tarefa 10.2); `Presentation.Text` é o primeiro consumidor real que efetivamente pausa entre rodadas, salva sob demanda e retoma de um save (Tarefa 10.3); e esta tarefa comprova — com teste de integração ponta a ponta através do caminho real de execução, nunca apenas em testes isolados de cada módulo — que toda a cadeia de composição (`CompositionRoot` → `AppHost` → `SeasonLoopOrquestrador` → `Presentation.Text`) compartilha as mesmas instâncias de `IEventBus`/`EstatisticaAggregator`/`DebugInspector`, antes e depois de um ciclo completo de save/load, nunca pares paralelos desconectados (aplicação explícita e final de L19, corolário de L17, sobre o consumidor real introduzido pela Sprint 10). Nenhum dos 4 testes desta tarefa duplica cobertura já existente em `CompositionRootTests` (Sprint 8) ou `RelatorioDebugTemporadaTests` (Sprint 9) — todos exercitam especificamente o caminho de `Presentation.Text`, ainda não coberto até aqui. |

---

### [BF9-2 — DESEMPATE CANÔNICO DO EVENTLOGFORMATTER]

#### Tarefa 10.5 — `EventLogFormatter.Formatar`: Aplicar o Mesmo Desempate Canônico de `EstatisticaAggregator.EmOrdemCanonica` (BF9-2)

- **User Story:** Como **treinador**, quero que o log narrativo de uma partida exibido em texto ordene eventos com o mesmo tick empatado sempre da mesma forma determinística, para que a narrativa que eu leio nunca varie entre duas exibições do mesmo log (mesma garantia que as estatísticas já têm desde a Sprint 9).
- **Rastreabilidade:** RN-09, RN-30, NFR-05
- **Estimativa:** **P** (2 pontos) | Atribuição: Dev 1
- **Dependências:** Nenhuma (correção isolada em `Debug`, já registrada como débito atribuído à Sprint 10 no fechamento da Sprint 9)
- **Critérios de Aceite:**
  - [x] `EventLogFormatter.Formatar` substitui o atual `OrderBy(e => e.TimestampTick)` (desempate implícito por ordem de chegada, não determinístico) pelo mesmo critério canônico completo já usado por `EstatisticaAggregator.EmOrdemCanonica` (Sprint 9): `TimestampTick` → `MatchId` → `Tipo` → `ClubeId` → `AutorId` → `AlvoId` → `PosX` → `PosY` → `Descricao` (ordinal) → metadata serializado — reaproveitado via um método público/internal exposto por `Stats.EstatisticaAggregator` (ou extraído para um helper comum acessível por ambos os módulos, a definir na implementação: opção A, expor `EstatisticaAggregator.OrdemCanonica(eventos)` como método público; opção B, extrair o critério para um tipo `Core.OrdemCanonicaDeEventos` compartilhado — decisão de implementação, desde que o critério não seja duplicado por cópia-e-cola em dois arquivos).
  - [x] Nenhuma outra lógica de `EventLogFormatter` é alterada (placar, minuto/tag, rótulo) — mudança cirúrgica apenas no critério de ordenação.
  - [x] Testes: dado um log com múltiplos eventos de mesmo `TimestampTick` em ordens de entrada diferentes (permutações), `Formatar` produz sempre a mesma string de saída — reaproveitando o mesmo estilo de fixture já usado em `EstatisticaAggregatorEmOrdemCanonicaTests`/testes equivalentes da Sprint 9, sem duplicar a fixture; teste de regressão confirma que a suíte já existente de `EventLogFormatterTests` (Sprint 6/9) continua verde.
- **Arquivos envolvidos:** `Debug/EventLogFormatter.cs` (corrigido), `Stats/EstatisticaAggregator.cs` (método de ordenação canônica exposto, se opção A) ou novo tipo compartilhado em `Core` (se opção B), `Tests/Debug/EventLogFormatterTests.cs` (estendido)
- **Status:** ✅ Concluída

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---------|-----------------|-----------|
  | 2026-08-17 | Leitura de `iteration_10.md` (CA completo da Tarefa 10.5), `_context.md`, `iteration_9.md` (registro original de BF9-2), `governance/lessons.md` (L1-L19, com foco em L15/L19), `Debug/EventLogFormatter.cs` completo, `Stats/EstatisticaAggregator.cs` (`EmOrdemCanonica`/`SerializarMetadata`, já documentados como o critério canônico de referência desde a correção pós-BF9-5 na Sprint 9), `App/SeasonLoopOrquestrador.cs`/`RelatorioDebugTemporada.cs` (consumidores reais confirmados), `Tests/Debug/EventLogFormatterTests.cs` completo. Confirmado que `EmOrdemCanonica` já continha, em seu próprio comentário XML doc, a decisão registrada para este débito ("o `EventLogFormatter` deve aplicar o MESMO desempate") — optada a **opção A** do CA (expor `EstatisticaAggregator.EmOrdemCanonica` como método público), por já existir pronta, testada e documentada, evitando introduzir um tipo novo em `Core` sem necessidade (YAGNI). |
  | 2026-08-17 | Alterado `Stats/EstatisticaAggregator.cs`: `EmOrdemCanonica` mudou de `private static` para `public static` (assinatura/corpo inalterados) — único ponto de mapeamento do critério canônico na solution, agora reaproveitado por `Debug` sem duplicação. Estendido `Debug/Debug.csproj` com `ProjectReference` para `Stats/Stats.csproj` (sem referência circular: `Stats.csproj` não referencia `Debug`, confirmado antes da alteração). `Debug/EventLogFormatter.cs`: `using FutSimulator.Stats;` adicionado; `Formatar` substitui `eventos.OrderBy(e => e.TimestampTick).ToList()` por `EstatisticaAggregator.EmOrdemCanonica(eventos).ToList()` — mudança cirúrgica de uma linha, nenhuma outra lógica (placar, minuto/tag, rótulo) tocada. XML doc de `Formatar` ganhou um bloco `<remarks>` documentando o desempate canônico (BF9-2) e referenciando `EstatisticaAggregator.EmOrdemCanonica`. |
  | 2026-08-17 | Estendido `Tests/Debug/EventLogFormatterTests.cs` com 2 testes novos (mesmo estilo de fixture de `EstatisticaAggregatorTests`, família BF9-2 — clubes/eventos no mesmo `TimestampTick`, reaproveitado sem duplicar helpers): (1) `Formatar_EventosComTimestampEmpatado_UsaOMesmoDesempateCanonicoDoEstatisticaAggregator` — três eventos `Posse` empatados no mesmo tick, calcula o resultado esperado formatando a lista já pré-ordenada por `EstatisticaAggregator.EmOrdemCanonica` (prova direta de reaproveitamento, não reimplementação) e confirma que 4 permutações de entrada diferentes produzem exatamente a mesma string; (2) `Formatar_EventosComTimestampEmpatado_OrdemDasLinhasSegueEmOrdemCanonicaDoEstatisticaAggregator` — dois eventos `Falta` empatados, confirma evento a evento que a sequência de linhas de `Formatar` corresponde à sequência produzida por `EmOrdemCanonica` para o mesmo conjunto. |
  | 2026-08-17 | `dotnet build src/Debug/Debug.csproj`/`src/Stats/Stats.csproj` limpos (0 erros, 0 warnings novos; nenhuma referência circular). `dotnet test tests/Tests.csproj --filter "FullyQualifiedName~EventLogFormatter"` → 30/30 verdes (28 já existentes das Sprints 6/9 + 2 novos desta tarefa). `dotnet test tests/Tests.csproj` completo → **1244/1244 verdes, 0 falhas** (1242 baseline + 2 testes novos desta tarefa), confirmando zero regressão em toda a suíte pré-existente. Tarefa 10.5 marcada `✅ Concluída`. **Débito BF9-2** (registrado originalmente em `iteration_9.md`, Sprint 9, seção de Débitos Técnicos, e propagado como item de baixo esforço a resolver cedo na Sprint 10 em `_context.md`) está **formalmente resolvido**: `EventLogFormatter` e `EstatisticaAggregator` agora compartilham literalmente o mesmo critério de desempate canônico (mesmo método, não duas implementações equivalentes por cópia), eliminando o risco de `RelatorioDebugTemporada`/`SeasonLoopConsole` (consumidores reais, Tarefas 9.7/10.3) exibirem uma ordem de eventos empatados divergente da usada nas estatísticas agregadas. |

---

### [MODO ESPECTADOR E TELAS DE FLUXO]

#### Tarefa 10.6 — Tela de Seleção de Clube e Fluxo de Início de Temporada

- **User Story:** Como **treinador**, quero escolher qual clube vou controlar antes do Draft começar, para participar da temporada como aquele clube específico.
- **Rastreabilidade:** RF-11, RF-01
- **Estimativa:** **M** (3 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefa 10.3 (laço interativo), Sprint 2 (Draft — `usuarioClubeId` já suportado por `IDraftOrchestrator.ExecutarDraft`)
- **Critérios de Aceite:**
  - [ ] Nova tela de console lista os clubes de base do mundo carregado (`WorldData.Clubes`) com índice numerado e captura a escolha do usuário via um `IUserInputStub` de console (novo, implementação real de `IUserInputStub` que lê `Console.ReadLine`, distinto dos stubs de teste já existentes) — nenhuma lógica de validação de escolha duplicada além da já existente em `IDraftOrchestrator`.
  - [ ] Fluxo inicial (`--novo-jogo`, Tarefa 10.2) encadeia: seleção de clube → Draft (usuário escolhe 1 de 5 candidatos por slot, reaproveitando `IUserInputStub.EscolherIndice`, Sprint 2) → Team Setup do clube do usuário (Tarefa 10.9) → início do laço de rodadas (Tarefa 10.3).
  - [ ] Testes: seleção de índice fora do intervalo é rejeitada com nova tentativa (nunca lança exceção não tratada para o usuário); fluxo completo com input fake (não interativo) roda ponta a ponta sem travar.
- **Arquivos envolvidos:** `Presentation.Text/ConsoleUserInput.cs` (novo — implementação real de `IUserInputStub`), `Presentation.Text/SelecaoDeClubeConsole.cs` (novo), `Tests/Presentation.Text/SelecaoDeClubeConsoleTests.cs` (novo)
- **Status:** ⬜ Pendente

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---------|-----------------|-----------|

---

#### Tarefa 10.7 — Narrativa de Partida em Console (Modo Espectador)

- **User Story:** Como **treinador**, quero acompanhar uma partida do meu clube em texto, evento a evento, com placar atualizado, para "assistir" ao jogo sem gráficos.
- **Rastreabilidade:** RF-16, RF-17 (estrutural — ver decisão de escopo)
- **Estimativa:** **M** (3 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefa 10.5 (`EventLogFormatter` corrigido — BF9-2)
- **Critérios de Aceite:**
  - [ ] Novo componente `NarrativaDePartidaConsole` recebe o `MatchResult` já produzido por `IMatchEngine.ExecutarPartida` (partida já concluída — modo espectador, ver decisão de escopo: nenhuma exibição incremental durante a execução real da partida, já que a Match Engine não expõe pontos de pausa intra-partida nesta sprint) e imprime o log formatado via `EventLogFormatter.Formatar`, linha a linha, com a opção de "modo sem renderização" (RF-16 — apenas o placar final é exibido, sem o log completo) selecionável antes de cada partida.
  - [ ] Nunca acessa `MatchState`/tipos `internal` de `MatchEngine` — apenas `MatchResult`/`EventoDePartida` (API pública, RN-06).
  - [ ] Testes: com um `MatchResult` fixture conhecido, a saída de console contém as linhas esperadas na ordem esperada (mesmo texto que `EventLogFormatter.Formatar` produziria isoladamente — nenhuma lógica de narrativa duplicada); modo "sem renderização" produz apenas uma linha de placar final.
- **Arquivos envolvidos:** `Presentation.Text/NarrativaDePartidaConsole.cs` (novo), `Tests/Presentation.Text/NarrativaDePartidaConsoleTests.cs` (novo)
- **Status:** ⬜ Pendente

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---------|-----------------|-----------|

---

#### Tarefa 10.8 — Tela de Classificação e Resumo de Rodada

- **User Story:** Como **treinador**, quero consultar a classificação atual do Brasileirão e um resumo dos resultados da última rodada, a qualquer momento entre rodadas, para acompanhar minha posição na competição.
- **Rastreabilidade:** RF-16 (fluxo de console)
- **Estimativa:** **P** (2 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefa 10.3 (laço interativo)
- **Critérios de Aceite:**
  - [ ] Nova tela `ClassificacaoConsole` formata `SeasonCalendario.ClassificacaoBrasileirao` (já ordenada via `CriterioDesempateResolver.Ordenar`, RN-20 — nenhum critério de desempate próprio) em tabela textual (posição, clube, P, V, E, D, GP, GC, SG).
  - [ ] Menu do laço interativo (Tarefa 10.3) ganha a opção "ver classificação"/"ver resumo da última rodada" sem interromper a progressão do loop.
  - [ ] Testes: tabela renderizada bate com a ordenação já validada nos testes de `CriterioDesempateResolver` (Sprint 7) para uma fixture conhecida; clube sem nenhum jogo disputado ainda aparece com zeros (sem exceção).
- **Arquivos envolvidos:** `Presentation.Text/ClassificacaoConsole.cs` (novo), `Tests/Presentation.Text/ClassificacaoConsoleTests.cs` (novo)
- **Status:** ⬜ Pendente

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---------|-----------------|-----------|

---

#### Tarefa 10.9 — Tela de Team Setup (Escalação + TeamIdentity) do Usuário

- **User Story:** Como **treinador**, quero ajustar a escalação e a identidade tática do meu clube antes de cada partida, através de um menu de texto, para preparar minha equipe do meu jeito.
- **Rastreabilidade:** RF-14, RF-15
- **Estimativa:** **G** (5 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefa 10.6 (seleção de clube), Sprint 3 (`IEscalacaoValidator`, `TeamIdentity.Criar`)
- **Critérios de Aceite:**
  - [ ] Nova tela `TeamSetupConsole` permite ao usuário escolher titulares/reservas do próprio elenco (`ClubeParticipante.Elenco`) e os 8 componentes de `TeamIdentity`, validando via `IEscalacaoValidator.ValidarEscalacao`/`TeamIdentity.Criar` já existentes (Sprint 3) — nenhuma lógica de validação reimplementada; erros de validação são exibidos ao usuário com nova tentativa, nunca propagados como exceção não tratada.
  - [ ] Acionável tanto no início da temporada (fluxo da Tarefa 10.6, RF-14 "antes de cada partida") quanto a qualquer momento do laço interativo (Tarefa 10.3) entre rodadas.
  - [ ] Testes: escalação inválida (ex.: 10 titulares) é rejeitada com mensagem clara e nova tentativa solicitada; escalação/TeamIdentity válidas são persistidas no `ClubeParticipante` (mesmos setters já usados por `SeasonLoopOrquestrador.ExecutarTeamSetup`, Sprint 8).
- **Arquivos envolvidos:** `Presentation.Text/TeamSetupConsole.cs` (novo), `Tests/Presentation.Text/TeamSetupConsoleTests.cs` (novo)
- **Status:** ⬜ Pendente

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---------|-----------------|-----------|

---

#### Tarefa 10.10 — Tela de Artilharia e Estatísticas de Temporada

- **User Story:** Como **treinador**, quero consultar o ranking de artilheiros, cartões e estatísticas coletivas dos clubes a qualquer momento da temporada em andamento, para acompanhar o desempenho individual e coletivo.
- **Rastreabilidade:** RF-08 (parcial, disponível durante a temporada — não apenas no encerramento)
- **Estimativa:** **M** (3 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefa 10.3, Sprint 9 (`SeasonRankingJogadores.Derivar`, `EstatisticaClubeTemporada.Derivar`)
- **Critérios de Aceite:**
  - [ ] Nova tela `ArtilhariaConsole` deriva os rankings via `SeasonRankingJogadores.Derivar(EstatisticaAggregator.EventosAcumulados)` (Sprint 9, sem reimplementação) e formata em tabela textual (top N configurável, padrão 10); documenta a limitação já conhecida (assistências estruturalmente zeradas, Sprint 9) na própria tela, nunca escondida do usuário.
  - [ ] Acionável a qualquer momento do laço interativo (Tarefa 10.3), inclusive antes do fim da temporada (ranking parcial, consistente com o log acumulado até aquele ponto).
  - [ ] Testes: ranking exibido bate com uma chamada direta a `SeasonRankingJogadores.Derivar` sobre o mesmo log (nenhuma lógica duplicada); log vazio (início da temporada, nenhuma partida disputada) produz tela vazia sem exceção.
- **Arquivos envolvidos:** `Presentation.Text/ArtilhariaConsole.cs` (novo), `Tests/Presentation.Text/ArtilhariaConsoleTests.cs` (novo)
- **Status:** ⬜ Pendente

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---------|-----------------|-----------|

---

#### Tarefa 10.11 — Tela de Resumo de Fim de Temporada e Rejogabilidade

- **User Story:** Como **treinador**, quero ver um resumo completo ao final da temporada (campeões, classificação final, artilheiro, destaque, recordes) e poder iniciar uma nova temporada imediatamente, para fechar o ciclo de uma partida e começar outra sem reiniciar o programa.
- **Rastreabilidade:** RF-08, RF-01
- **Estimativa:** **M** (3 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefa 10.3, Sprint 9 (`ResumoDeTemporada`, `SeasonLoopOrquestrador.IniciarNovaTemporada`)
- **Critérios de Aceite:**
  - [ ] Nova tela `ResumoDeTemporadaConsole` formata `SeasonLoopOrquestrador.ObterResumoDeTemporada` (Sprint 9) — campeões dos três torneios, classificação final, artilheiro/assistente/cartões, `SeasonRecords`, destaque da temporada — em texto legível, sem recalcular nenhum dado.
  - [ ] Ao final da exibição, oferece a opção de iniciar nova temporada via `SeasonLoopOrquestrador.IniciarNovaTemporada` (RF-01) — reaproveitando a mesma instância corrente do orquestrador (nunca criando um novo `SeasonLoopOrquestrador` à parte, reforçando L19/BF9-13: `Presentation.Text` deve continuar observando `AppHost.EventBus`/`EstatisticaAggregator`/`InspectorDebug` corretos após a rejogabilidade, já que estes são propriedades computadas que encaminham para o orquestrador).
  - [ ] Testes: tela renderizada a partir de um `ResumoDeTemporada` fixture contém todos os campos esperados; aceitar "nova temporada" aciona `IniciarNovaTemporada` e o laço retoma normalmente sobre o novo estado (mesmo padrão de teste incremental da Tarefa 10.1, mas cobrindo o caminho de UI).
- **Arquivos envolvidos:** `Presentation.Text/ResumoDeTemporadaConsole.cs` (novo), `Tests/Presentation.Text/ResumoDeTemporadaConsoleTests.cs` (novo)
- **Status:** ⬜ Pendente

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---------|-----------------|-----------|

---

### [VELOCIDADES DE REPRODUÇÃO]

#### Tarefa 10.12 — Velocidades de Reprodução 1x/2x/4x/8x na Narrativa de Partida

- **User Story:** Como **treinador**, quero controlar a velocidade com que o log de uma partida é exibido em texto (1x, 2x, 4x ou 8x), para assistir rapidamente a jogos que já sei o resultado ou acompanhar com calma um jogo decisivo.
- **Rastreabilidade:** RF-16, NFR-03
- **Estimativa:** **P** (2 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefa 10.7 (narrativa de partida em console)
- **Critérios de Aceite:**
  - [ ] `NarrativaDePartidaConsole` ganha um parâmetro de velocidade (enum `VelocidadeReproducao { X1, X2, X4, X8 }`) que controla exclusivamente o intervalo de exibição entre linhas já formatadas (`Task.Delay`/`Thread.Sleep` proporcionalmente reduzido, nunca alterando o conteúdo/ordem do log) — a Match Engine já rodou a partida inteira antes desta exibição (modo espectador, decisão de escopo desta sprint), então "velocidade" aqui é puramente de exibição textual, não de simulação.
  - [ ] Selecionável pelo usuário antes de cada partida ou como preferência padrão do laço interativo (Tarefa 10.3).
  - [ ] Testes: com um relógio/delay injetável (fake), X8 produz um tempo total de exibição proporcionalmente menor que X1 para o mesmo log, mantendo a mesma sequência/conteúdo de linhas (nenhuma linha pulada).
- **Arquivos envolvidos:** `Presentation.Text/NarrativaDePartidaConsole.cs` (estendido), `Presentation.Text/VelocidadeReproducao.cs` (novo), `Tests/Presentation.Text/NarrativaDePartidaConsoleTests.cs` (estendido)
- **Status:** ⬜ Pendente

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---------|-----------------|-----------|

---

### [IMATCHCOMMAND ESTRUTURAL E FECHAMENTO]

#### Tarefa 10.13 — `IMatchCommand`: Contrato Estrutural de Substituição/Ajuste Tático (Sem Wiring Real)

- **User Story:** Como **desenvolvedor**, quero um contrato bem definido e testado para comandos de partida (substituição, ajuste tático), mesmo sem um mecanismo real de injeção durante o tick da Match Engine ainda, para que a Sprint 11 (que precisará do mesmo mecanismo para a visualização 2D) tenha um ponto de partida testado em vez de desenhar o contrato do zero.
- **Rastreabilidade:** RF-17 (estrutural), RN-06, RN-26
- **Estimativa:** **M** (3 pontos) | Atribuição: Dev 1
- **Dependências:** Nenhuma (novo tipo isolado, sem dependência do restante da sprint)
- **Critérios de Aceite:**
  - [ ] Novo tipo `IMatchCommand` (namespace a definir na implementação — candidato: `Season` ou um novo módulo mínimo `MatchCommands` compartilhável pela Sprint 11, decisão de implementação) com ao menos dois comandos concretos: `SubstituicaoCommand` (jogador que sai, jogador que entra, minuto/contexto de solicitação) e `AjusteTaticoCommand` (componente de `TeamIdentity` alterado, novo valor) — cada um imutável e validável estruturalmente (ex.: jogador que entra precisa estar entre os reservas do elenco) sem depender de nenhum tipo `internal` de `MatchEngine`.
  - [ ] Validação estrutural de cada comando é testável isoladamente, sem exigir uma partida em execução (pura função de validação sobre `Escalacao`/`ClubeParticipante` — RN-06: o comando em si nunca muta nada, apenas representa uma intenção validável).
  - [ ] Documentação explícita (XML doc) no próprio tipo, apontando esta decisão de escopo: comando estrutural, aguardando o mecanismo de injeção tick-a-tick da Match Engine (débito nomeado para a Sprint 11) — mesmo padrão de nota de rastreabilidade já usado em débitos anteriores (L17).
  - [ ] Testes: `SubstituicaoCommand` com jogador que entra fora dos reservas é rejeitado; `AjusteTaticoCommand` com valor fora do domínio válido de `TeamIdentity` é rejeitado; comandos válidos são aceitos e imutáveis.
- **Arquivos envolvidos:** `Season/IMatchCommand.cs` (novo, ou módulo a definir), `Season/SubstituicaoCommand.cs` (novo), `Season/AjusteTaticoCommand.cs` (novo), `Tests/Season/MatchCommandTests.cs` (novo)
- **Status:** ⬜ Pendente

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---------|-----------------|-----------|

---

#### Tarefa 10.14 — Captura de `IMatchCommand` na UI de Console (Sem Efeito na Partida — Preparação para Sprint 11)

- **User Story:** Como **treinador**, quero poder registrar uma intenção de substituição ou ajuste tático através do menu de console mesmo que ela ainda não afete a partida em execução nesta sprint, para que a interface já esteja pronta assim que a Sprint 11 conectar o mecanismo real.
- **Rastreabilidade:** RF-17 (estrutural)
- **Estimativa:** **P** (2 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefa 10.13 (`IMatchCommand`), Tarefa 10.7 (narrativa de partida)
- **Critérios de Aceite:**
  - [ ] Menu de console durante/entre a exibição de uma partida (Tarefa 10.7/10.12) oferece a opção de montar um `SubstituicaoCommand`/`AjusteTaticoCommand` via input do usuário, valida-o (Tarefa 10.13) e exibe explicitamente ao usuário a mensagem "comando registrado — será aplicado quando o modo assistido em tempo real estiver disponível (Sprint 11)" — nunca finge que o comando teve efeito real na partida já concluída (honestidade de interface, evita expectativa quebrada).
  - [ ] Nenhuma tentativa de mutar `MatchResult`/qualquer estado da partida já executada (RN-06) — o comando é apenas capturado e descartado/logado ao final desta sprint.
  - [ ] Testes: comando inválido é rejeitado com nova tentativa; comando válido é aceito e a mensagem de "aguardando Sprint 11" é exibida; nenhuma exceção ao tentar aplicar um comando fora de uma partida em exibição.
- **Arquivos envolvidos:** `Presentation.Text/ComandoDePartidaConsole.cs` (novo), `Tests/Presentation.Text/ComandoDePartidaConsoleTests.cs` (novo)
- **Status:** ⬜ Pendente

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---------|-----------------|-----------|

---

#### Tarefa 10.15 — Fechamento: Regressão Completa, Encapsulamento e Registro de Débito para a Sprint 11

- **User Story:** Como **equipe de qualidade**, quero confirmar que toda a Sprint 10 fecha sem regressão na suíte completa (1224/1224 + novos), com `Presentation.Text` estruturalmente isolada de `MatchEngine`, e com o débito de interatividade em tempo real formalmente registrado para a Sprint 11, para fechar a sprint com a mesma disciplina de rastreabilidade das sprints anteriores (L16 — nunca afirmar "zero débito" antes do sign-off final).
- **Rastreabilidade:** RN-06, RN-09, NFR-06/07
- **Estimativa:** **M** (3 pontos) | Atribuição: Dev 1
- **Dependências:** Todas as tarefas anteriores desta sprint
- **Critérios de Aceite:**
  - [ ] `dotnet test` completo roda 100% verde (baseline 1224/1224 da Sprint 9 + todos os testes novos da Sprint 10), sem regressão em nenhuma suíte pré-existente.
  - [ ] Teste de reflexão/arquitetura confirma que `Presentation.Text` não referencia nenhum tipo `internal` de `MatchEngine`, nem acessa `MatchState` por qualquer caminho indireto (mesmo padrão de `AppEncapsulamentoTests`/`StatsEncapsulamentoTests`).
  - [ ] Ao menos uma rodada de Bug Finder (recomendado: focada no ciclo save/pausa/retomada real, por ser a prioridade #1 da sprint, e na cadeia de DI compartilhada, L19) é executada e triada antes de a seção "Débitos Técnicos" deste documento afirmar qualquer estado de conclusão (L16 — nunca afirmar "zero débito"/"100% concluído" antes do sign-off).
  - [ ] Débito de interatividade em tempo real durante a partida (mecanismo tick-a-tick da Match Engine + wiring real de `IMatchCommand`) fica formalmente registrado nesta seção como escopo obrigatório da Sprint 11, nomeando explicitamente as Tarefas 10.13/10.14 como o ponto de partida já pronto.
- **Arquivos envolvidos:** Suíte de testes completa (`Tests/`), este documento (seção "Débitos Técnicos", ao final da execução da sprint)
- **Status:** ⬜ Pendente

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---------|-----------------|-----------|

---

## Caminho Crítico

```
10.1 (passo incremental) → 10.2 (save/load fiado) → 10.3 (laço interativo) → 10.4 (testes L19 ponta a ponta)
                                                          │
10.5 (BF9-2, paralelizável com 10.1-10.4) ────────────────┤
                                                          │
                                                          ▼
                                    10.6 → 10.7 → 10.8/10.9/10.10/10.11 (paralelizáveis entre si)
                                                          │
                                                          ▼
                                                       10.12
                                                          │
10.13 (paralelizável com todo o resto) ──────────────────┤
                                                          ▼
                                                10.14 → 10.15 (fechamento)
```

O caminho crítico real é 10.1 → 10.2 → 10.3 → 10.6 → 10.7 → 10.12 → 10.14 → 10.15 (23 pontos), pois todas as telas de fluxo dependem do laço interativo existir, e a captura de `IMatchCommand` na UI depende tanto do contrato (10.13) quanto da narrativa de partida (10.7) existirem.

## Riscos

| # | Risco | Impacto | Mitigação |
|---|-------|---------|-----------|
| R-10.1 | Refatoração de `ExecutarTemporadaCompleta` para reaproveitar `ExecutarProximoPasso` (Tarefa 10.1) introduz regressão sutil no ciclo de intercalação Brasileirão/Copa/Libertadores já testado nas Sprints 8/9 | Alto | Suíte de equivalência estrutural explícita entre os dois modos de execução (CA da Tarefa 10.1) antes de qualquer tarefa subsequente depender do novo método |
| R-10.2 | Ciclo completo de save → load → continuação com o laço interativo real (não apenas os serviços isolados de `Persistence`) esconde um caso de borda não coberto pelos testes das Sprints 8/9 (ex.: save no meio de uma fase de mata-mata com desempate pendente) | Médio | Reaproveitar deliberadamente as fixtures de mata-mata concorrente já usadas no Bug Finder da Sprint 8 nos testes da Tarefa 10.2; rodada de Bug Finder dedicada ao ciclo save/retomada (Tarefa 10.15) |
| R-10.3 | Expectativa do usuário sobre `IMatchCommand` (Tarefa 10.14) ser mal-entendida como "substituição funcionando de verdade" | Baixo | Mensagem explícita de UI ("aguardando Sprint 11") e documentação clara na seção de Decisão de Escopo deste documento |
| R-10.4 | Extração do critério de ordenação canônica compartilhado entre `Stats` e `Debug` (Tarefa 10.5) introduz uma dependência de módulo indesejada (ex.: `Debug` passando a depender de `Stats`, ou vice-versa, quebrando a separação já estabelecida) | Baixo | Preferir extrair o critério para `Core` (módulo já compartilhado por todos) em vez de criar dependência cruzada `Stats`↔`Debug`; decisão de implementação documentada no CA da Tarefa 10.5 |

## Definição de Pronto

- [ ] Todas as 15 tarefas com Status ✅ Concluída
- [ ] `dotnet test` completo 100% verde (baseline 1224/1224 + novos), confirmado **após** a rodada final de Bug Finder (L16)
- [ ] Loop de temporada pausável de fato entre rodadas via `Presentation.Text`, com save/load real fiado em `CompositionRoot`/`Program.cs` — débito da Tarefa 8.12 formalmente fechado
- [ ] Cadeia de DI (`Program.cs` → `CompositionRoot` → `AppHost` → `SeasonLoopOrquestrador` → `Presentation.Text`) comprovadamente compartilhando as mesmas instâncias de `IEventBus`/`EstatisticaAggregator`/`DebugInspector`, inclusive após save/load e após `IniciarNovaTemporada` (L19)
- [ ] `EventLogFormatter.Formatar` usando o mesmo desempate canônico de `EstatisticaAggregator.EmOrdemCanonica` (BF9-2 fechado)
- [ ] Modo espectador completo em texto: narrativa de partida, telas de Draft/Team Setup/Classificação/Artilharia/Resumo, velocidades 1x/2x/4x/8x
- [ ] `IMatchCommand` definido, testado e documentado como estrutural (sem wiring real), com débito formalmente nomeado para a Sprint 11
- [ ] `Presentation.Text` comprovadamente sem nenhuma referência a tipos `internal`/`MatchState` de `MatchEngine` (RN-06)
- [ ] `_context.md` atualizado ao final da sprint com a decisão de escopo (Opção B) e o débito nomeado para a Sprint 11
