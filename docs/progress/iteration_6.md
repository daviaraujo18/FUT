# Iteration 6 — Match Engine Integração: Stats + Debug + Testes Determinísticos + Débito Técnico

> Status: ✅ Concluída (2026-08-02) | Período: 2 semanas | Dependências: Sprint 5 (Match Engine completo: Utility AI, Probability Engine, Rules Engine, KnockoutRules, Fatigue), Sprint 2 (Season para seed)
> Stack: C#/.NET 8, xUnit, IEventBus (ADR-007), IRandomEngine (ADR-006), persistência JSON (ADR-003, referência futura)

## Desenvolvedores

| Dev | Perfil | Foco |
|-----|--------|------|
| Dev 1 | Full-stack .NET | Toda a Sprint 6 |

> Mantida a composição de time único das Sprints 4 e 5 (Dev 1, full-stack .NET), por continuidade de contexto sobre a Match Engine — módulo mais crítico do projeto (Épico 4).

## Objetivo

Fechar o Épico 4 (Match Engine) com o pipeline `EventBus → Stats → Debug` completo, uma suíte de testes de replay determinístico verde (ADR-008) e o benchmark de performance validado (NFR-01: rodada de 10 partidas ≤5s). Adicionalmente, a Sprint 6 assume formalmente **três itens de débito técnico** herdados e registrados pelo CTO ao final da Sprint 5 (`iteration_5.md`, seção "Débito Técnico Registrado para Sprint 6"): calibração de probabilidade da Rules Engine, débito envelhecido de Draft/TeamIdentity (Sprint 2/3), e limpeza de código morto no `PenaltyResolver`.

## Requisitos Cobertos

- **RFs:** RF-20 (Stats derivado do log), RF-22 (assinantes read-only do EventBus), RF-28 (exposição de candidatos/scores da Utility AI), RF-29 (log de eventos legível)
- **RNs:** RN-05 (explicabilidade via metadados), RN-06 (MatchState não vaza fora do módulo), RN-09 (Stats deriva exclusivamente do log de eventos, nunca de acesso direto ao MatchState), RN-29 (RandomEngine central), RN-30 (determinismo total)
- **NFRs:** NFR-01 (rodada de 10 partidas ≤5s sem renderização), NFR-04 (reprodutibilidade), NFR-05 (log de eventos reconstrói narrativa completa)

## Decisão de Priorização do Sprint Planner — Escopo do Débito Herdado

O `implementation_plan.md` (linha 109) atribui explicitamente à Sprint 6 apenas a **calibração de probabilidade** (`FoulDetector`/`OffsideDetector`/`PenaltyResolver`). O débito de **Draft/TeamIdentity/Season** (9 testes, origem Sprint 2/3) não está no escopo macro original da Sprint 6 no plano — mas o CTO, ao fechar o DoD da Sprint 5 (`iteration_5.md`, 2026-07-31), recomendou explicitamente que a Sprint 6 assuma também esse grupo, por compartilhar o mesmo gate de qualidade ("`dotnet test` verde") e por já estar envelhecido por 3 sprints sem dono formal.

**Decisão:** incorporar os dois grupos nesta sprint, como tarefas rastreáveis distintas (Tarefas 6.11 e 6.12), pelos seguintes motivos:
1. A causa raiz do grupo TeamIdentity já é conhecida (`governance/lessons.md`, L9 — `record struct` com `Dictionary`/`IReadOnlyDictionary` sem igualdade por valor) — baixo esforço, baixo risco.
2. O grupo Draft ainda não foi diagnosticado em detalhe — será tratado como tarefa de investigação + correção, com estimativa mais conservadora e critério de aceite que aceita "causa raiz documentada" como resultado mínimo caso a correção completa não caiba no orçamento da sprint.
3. Não fechar esse débito nesta sprint significaria adiá-lo pela 4ª vez consecutiva (Sprint 3 → 4 → 5 → 6), o que a própria governança (`agent-governance.md`, gestão de tech debt) desaconselha.
4. Caso a Tarefa 6.11 (Draft) não seja concluída dentro da sprint, ela deve ser **re-registrada explicitamente** como débito para a Sprint 7 — nunca deixada implícita novamente.

## Backlog

### [STATS]

#### Tarefa 6.1 — Stats: Derivação de Classificação a partir do Log de Eventos

- **User Story:** Como **módulo Stats**, quero derivar a `Classificacao` (pontos, vitórias, empates, derrotas, saldo de gols) exclusivamente a partir do log de `EventoDePartida` publicado pelo `EventBus`, para que nunca haja acesso direto ao `MatchState` privado da Match Engine (RN-09, RN-06).
- **Rastreabilidade:** RF-20, RN-09, RN-06
- **Estimativa:** **M** (3 pontos) | Atribuição: Dev 1
- **Dependências:** Sprint 5 (Match Engine completa, eventos `Gol` publicados)
- **Critérios de Aceite:**
  - [x] `Stats` é um projeto/módulo separado que assina o `IEventBus` como **read-only** — nenhuma referência a tipos `internal` do `MatchEngine`.
  - [x] `ClassificacaoCalculator` deriva pontos/V/E/D/saldo de gols exclusivamente dos eventos `Gol` e do resultado final (`MatchResult`) publicado — nunca lê `MatchState.Score` diretamente.
  - [x] Testes: dado um log de eventos conhecido (fixture), a classificação derivada bate com o resultado esperado; teste de reflexão garante que `Stats` não referencia nenhum tipo `internal` de `MatchEngine`.
- **Arquivos envolvidos:** `Stats/ClassificacaoCalculator.cs` (novo), `Stats/IEventBusSubscriber.cs` (novo, se ainda não existir de Sprint 1)
- **Status:** ✅ Concluída

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---------|-----------------|-----------|
  | 2026-07-31 | Verificado que `src/Stats/Stats.csproj` já existia desde a Sprint 1 (apenas referenciando `Core`), mas vazio — nenhum tipo implementado ainda. Adicionadas `ProjectReference` para `Season.csproj` (para `ClubeParticipanteId`) e `MatchEngine.csproj` (apenas para consumir os tipos públicos `EventoDePartida`/`MatchResult`/`TipoEvento`/`Score` — nenhum tipo `internal` é acessível via C# mesmo com a referência de projeto). | Estrutura base do módulo pronta. |
  | 2026-07-31 | Criado `Stats/IEventBusSubscriber.cs` (contrato read-only de assinatura do `IEventBus`) e `Stats/Classificacao.cs` (record struct imutável com `Pontos`/`Vitorias`/`Empates`/`Derrotas`/`GolsPro`/`GolsContra`/`SaldoGols`, método `RegistrarPartida` que aplica a regra de pontos corridos 3/1/0). | Modelo de domínio de Stats criado sem qualquer dependência de `MatchState`. |
  | 2026-07-31 | Criado `Stats/ClassificacaoCalculator.cs`: implementa `IEventBusSubscriber`, assina `EventoDePartida` via `IEventBus` (handler somente leitura, nunca publica de volta), expõe `DerivarGolsPorClube` (deriva contagem de gols exclusivamente do log de eventos, usando o campo público `EventoDePartida.ClubeId`) e `RegistrarResultado` (atualiza a classificação de mandante/visitante a partir de `MatchResult.PlacarFinal` — nunca de `MatchState.Score`). | RN-09/RN-06 satisfeitas: nenhum acesso a estado interno da Match Engine. |
  | 2026-07-31 | Adicionada `ProjectReference` de `Stats.csproj` em `tests/Tests.csproj`. Criados `tests/Stats/ClassificacaoCalculatorTests.cs` (5 testes: vitória do mandante, empate, acúmulo de múltiplas partidas, derivação de gols a partir de log fixture, assinatura via `InProcessEventBus`) e `tests/Architecture/StatsEncapsulamentoTests.cs` (2 testes de reflexão: nenhum tipo público de `Stats` expõe/recebe/retorna tipo `internal` de `MatchEngine` em métodos, propriedades ou campos; `Subscribe` consome exclusivamente `IEventBus`/`EventoDePartida`, nunca `MatchState`). | 7 testes novos, todos verdes. |
  | 2026-07-31 | `dotnet build tests/Tests.csproj` sem erros (apenas warnings pré-existentes, nenhum novo). `dotnet test tests/Tests.csproj --filter "FullyQualifiedName~Stats\|FullyQualifiedName~Architecture"` → 7/7 verdes. `dotnet test tests/Tests.csproj` completo → 784 aprovados / 20 falhas, todas as 20 falhas pré-existentes (débito de calibração `FoulDetector`/`OffsideDetector`/`PenaltyResolver` + aging debt `Draft`/`TeamIdentity`, já documentado em `iteration_5.md` para as Tarefas 6.10a-c/6.11/6.12) — nenhuma regressão introduzida pela Tarefa 6.1. Nota: `dotnet build FutSimulator.sln` falha por `src/Debug/Debug.csproj` ainda não existir no repositório (escopo da Tarefa 6.4, fora desta tarefa) — build isolado via `tests/Tests.csproj` usado como alternativa válida. | Nenhuma regressão; débito pré-existente inalterado. |

---

#### Tarefa 6.2 — Stats: EstatísticaJogador e EstatísticaClube

- **User Story:** Como **módulo Stats**, quero derivar estatísticas individuais (gols, assistências, cartões, minutos jogados) e coletivas (posse aproximada, finalizações, faltas cometidas/sofridas) exclusivamente do log de eventos, para que qualquer estatística exibida seja auditável e reconstruível a partir do histórico da partida (RF-20, NFR-05).
- **Rastreabilidade:** RF-20, RN-09, NFR-05
- **Estimativa:** **G** (5 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefa 6.1 (estrutura base do módulo Stats)
- **Critérios de Aceite:**
  - [x] `EstatisticaJogador` agrega, por jogador: gols, assistências, cartões amarelos/vermelhos, faltas cometidas/sofridas, minutos jogados (considerando substituições, quando existirem a partir da Sprint 10).
  - [x] `EstatisticaClube` agrega, por clube: gols pró/contra, finalizações, escanteios, faltas, posse aproximada (derivada de `Possession` nos eventos, não do estado bruto).
  - [x] Ambas as agregações são recalculáveis a qualquer momento a partir do log completo (idempotência — rodar duas vezes sobre o mesmo log produz o mesmo resultado).
  - [x] Testes: fixture de log com gols/cartões/faltas conhecidos produz estatísticas esperadas; recálculo duplicado é idempotente; jogador sem participação na partida não aparece com estatísticas fantasmas.
- **Arquivos envolvidos:** `Stats/EstatisticaJogador.cs` (novo), `Stats/EstatisticaClube.cs` (novo), `Stats/EstatisticaAggregator.cs` (novo)
- **Status:** ✅ Concluída

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---------|-----------------|-----------|
  | 2026-07-31 | Investigado o log real de `EventoDePartida` emitido pela Match Engine (`MatchController.cs`, `RulesEngine.cs`, `SetPieceResolver.cs`): confirmado que `ClubeId` é hoje sempre `null` para Gol/Falta/Finalização/Escanteio (apenas `AutorId`/`AlvoId` são preenchidos na prática), que não existe vínculo típado entre `Passe` e `Gol` (sem conceito de assistência no log ainda) e que `Substituicao` identifica apenas o jogador que sai via `AlvoId` (o jogador que entra só aparece em `Metadata["jogador_entrada"]` quando `modoDebug=true`). Essas descobertas definiram o desenho das agregações desta tarefa. | Design fundamentado no log real, sem invenção de eventos/campos inexistentes. |
  | 2026-07-31 | Criado `Stats/EstatisticaJogador.cs` (record struct imutável: `Gols`, `Assistencias`, `CartoesAmarelos`, `CartoesVermelhos`, `FaltasCometidas`, `FaltasSofridas`, `MinutosJogados`, com métodos `Registrar*` que retornam nova instância via `new(...)` — seguindo o mesmo padrão de `Classificacao.RegistrarPartida`, já que `record struct` com propriedades apenas `get` não suporta `with`). `Assistencias` documentada como permanecendo sempre zerada nesta sprint (sem dado de origem no log até a Match Engine vincular `Passe`→`Gol`). | Modelo de domínio sem dependência de `MatchState`. |
  | 2026-07-31 | Criado `Stats/EstatisticaClube.cs` (record struct imutável: `GolsPro`, `GolsContra`, `Finalizacoes`, `Escanteios`, `Faltas`, `PosseTicksAcumulados`, `PosseAproximadaPercentual`), mesmo padrão de construção imutável. | Modelo de domínio pronto. |
  | 2026-07-31 | Criado `Stats/EstatisticaAggregator.cs`: implementa `IEventBusSubscriber` (modo incremental via `Subscribe`/acumulação read-only) e expõe `DerivarEstatisticasJogadores`/`DerivarEstatisticasClubes` estáticos e puros (idempotentes por construção — sem estado externo). Jogadores: qualquer aparição como `AutorId`/`AlvoId` em qualquer evento registra participação (evita estatísticas fantasmas); `Gol`/`CartaoAmarelo`/`CartaoVermelho`/`Falta` incrementam os contadores; `Substituicao` calcula minutos jogados do jogador que sai (`AlvoId` + `TimestampTick`) e, quando `Metadata["jogador_entrada"]` está disponível (modoDebug), também do jogador que entra; demais jogadores assumem a duração total da partida (bom senso explícito do critério de aceite, já que substituições completas só chegam na Sprint 10). Clubes: agregados via `EventoDePartida.ClubeId` (convenção já estabelecida pela Tarefa 6.1/`ClassificacaoCalculator.DerivarGolsPorClube`, cujos testes/fixtures também populam `ClubeId` diretamente); `GolsContra` derivado por diferença entre os clubes participantes (sem precisar de contexto externo mandante/visitante); posse aproximada calculada pelo intervalo de tempo entre eventos `TipoEvento.Posse` consecutivos, nunca do estado bruto da bola. | RN-09/RN-06 satisfeitas; agregações puras e idempotentes. |
  | 2026-07-31 | Criado `tests/Stats/EstatisticaAggregatorTests.cs` (9 testes): fixture com gols/cartões/faltas conhecidos produz estatísticas esperadas; jogador sem participação não aparece no resultado; substituição calcula minutos de quem sai/entra; recálculo duplicado é idempotente (jogador e clube); fixture de clube com gols/finalizações/escanteios/faltas; posse aproximada derivada de eventos `Posse` consecutivos; assinatura via `InProcessEventBus` acumula estatísticas somente leitura. | 9 testes novos, todos verdes. |
  | 2026-07-31 | `dotnet build tests/Tests.csproj` sem erros (mesmos warnings pré-existentes, nenhum novo). `dotnet test tests/Tests.csproj --filter "FullyQualifiedName~Stats\|FullyQualifiedName~Architecture"` → 15/15 verdes (7 da Tarefa 6.1 + 9 desta tarefa; nenhum teste de arquitetura quebrou com os novos tipos de Stats). `dotnet test tests/Tests.csproj` completo → 792 aprovados / 20 falhas — mesmas 20 falhas pré-existentes documentadas na Tarefa 6.1 (calibração `FoulDetector`/`OffsideDetector`/`PenaltyResolver` + aging debt `Draft`/`TeamIdentity`); nenhuma regressão introduzida pela Tarefa 6.2. Build via `tests/Tests.csproj` usado como alternativa válida enquanto `src/Debug/Debug.csproj` não existir (L10, escopo da Tarefa 6.4). | Nenhuma regressão; débito pré-existente inalterado. |

---

#### Tarefa 6.3 — Stats: Estrutura Base de SeasonRecords (fundação, não finalização)

- **User Story:** Como **módulo Stats**, quero uma estrutura base de `SeasonRecords` (recordes de gols em uma partida, sequências de vitórias/invencibilidade, maior goleada) que possa ser incrementalmente atualizada partida a partida, para que a finalização completa na Sprint 9 (encerramento de temporada) reutilize essa fundação sem retrabalho estrutural.
- **Rastreabilidade:** RF-20, RN-09
- **Estimativa:** **M** (3 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefa 6.2 (EstatisticaJogador/Clube)
- **Critérios de Aceite:**
  - [x] `SeasonRecords` é um tipo imutável/incremental que recebe o resultado de cada partida encerrada e atualiza recordes (maior goleada, sequência de vitórias, artilheiro parcial) sem precisar reprocessar temporadas anteriores.
  - [x] Escopo explicitamente limitado a: estrutura de dados + atualização incremental. A finalização (exibição, ranking completo de fim de temporada) é escopo da Sprint 9 — **não implementar aqui**.
  - [x] Testes: uma sequência de 3 partidas fictícias atualiza corretamente sequência de vitórias e maior goleada.
- **Arquivos envolvidos:** `Stats/SeasonRecords.cs` (novo)
- **Status:** ✅ Concluída

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---------|-----------------|-----------|
  | 2026-07-31 | Lido `Stats/Classificacao.cs`, `Stats/ClassificacaoCalculator.cs`, `Stats/EstatisticaJogador.cs`, `Stats/EstatisticaAggregator.cs` para seguir o mesmo padrão de encapsulamento (record struct imutável, factory `Inicial()`, métodos `Registrar*` retornando nova instância). Confirmado que `ImmutableDictionary` já é usado no projeto (`MatchEngine/UtilityAI`), portanto adotado como padrão aceito para o estado interno incremental de `SeasonRecords`. | Design alinhado ao estilo já existente em Stats, sem inventar padrão novo. |
  | 2026-07-31 | Criado `Stats/SeasonRecords.cs`: `readonly record struct` imutável com `MaiorGoleadaDiferenca`/`MaiorGoleadaVencedorId`/`MaiorGoleadaPerdedorId` (goleada), `MaiorSequenciaVitorias`/`MaiorSequenciaVitoriasClubeId` e `MaiorSequenciaInvencibilidade`/`MaiorSequenciaInvencibilidadeClubeId` (sequências, mantendo o histórico "em andamento" por clube em `ImmutableDictionary` interno para nunca reprocessar partidas anteriores), e `ArtilheiroParcialId`/`ArtilheiroParcialGols` (acumulado por jogador). Único método público de atualização: `RegistrarPartida(mandanteId, visitanteId, golsMandante, golsVisitante, golsPorJogadorNaPartida?)`, que retorna uma nova instância combinando o resultado da partida atual com o estado já acumulado — nunca relê partidas anteriores. Escopo restrito à estrutura de dados e atualização incremental; explicitamente não implementada nenhuma finalização/exibição/ranking de fim de temporada (comentário `<remarks>` no arquivo referencia a Sprint 9). | Fundação estrutural pronta, reaproveitável sem retrabalho na Sprint 9. |
  | 2026-07-31 | Criado `tests/Stats/SeasonRecordsTests.cs` (5 testes): estado inicial zerado; sequência de 3 partidas fictícias (vitória, vitória maior goleada, derrota que interrompe a sequência) valida que a maior sequência de vitórias e a maior goleada são preservadas corretamente mesmo após a interrupção, sem reprocessar partidas anteriores; empate interrompe sequência de vitórias mas mantém sequência de invencibilidade; gols negativos lançam `ArgumentOutOfRangeException`; ausência de `golsPorJogadorNaPartida` não altera o artilheiro parcial. | 5 testes novos, todos verdes. |
  | 2026-07-31 | `dotnet build tests/Tests.csproj` sem erros (mesmos warnings pré-existentes, nenhum novo). `dotnet test tests/Tests.csproj --filter "FullyQualifiedName~Stats\|FullyQualifiedName~Architecture"` → 20/20 verdes (15 das Tarefas 6.1/6.2 + 5 desta tarefa). `dotnet test tests/Tests.csproj` completo → 797 aprovados / 20 falhas — mesmas 20 falhas pré-existentes já documentadas nas Tarefas 6.1/6.2 (calibração `FoulDetector`/`OffsideDetector`/`PenaltyResolver` + aging debt `Draft`/`TeamIdentity`); nenhuma regressão introduzida pela Tarefa 6.3. | Nenhuma regressão; débito pré-existente inalterado. |

---

### [DEBUG]

#### Tarefa 6.4 — Debug: Exposição de Candidatos e Scores da Utility AI (RF-28)

- **User Story:** Como **desenvolvedor/analista da partida**, quero que o módulo `Debug` exponha, para qualquer decisão de jogador, a lista completa de `AcaoCandidata` com seus scores e o fator vencedor (já publicados em `EventoDePartida.Metadata` desde a Sprint 5, Tarefa 5.2/5.12), para que qualquer decisão da IA possa ser inspecionada e justificada (RN-05, RF-28).
- **Rastreabilidade:** RF-28, RN-05
- **Estimativa:** **M** (3 pontos) | Atribuição: Dev 1
- **Dependências:** Sprint 5 (metadados de decisão já publicados via `modoDebug`)
- **Critérios de Aceite:**
  - [x] `Debug` é um módulo separado, assinante **read-only** do `IEventBus` — nunca acessa `MatchState` diretamente.
  - [x] `DebugInspector` (ou nome equivalente) consulta os metadados de `EventoDePartida` (`candidatos`, `acao_escolhida`, `score_vencedor`, `fatores_dominantes`, `atributo_chave`) e os expõe em formato consultável (ex.: por jogador, por tick, por tipo de ação).
  - [x] Funciona apenas quando a partida foi executada com `modoDebug = true` — se `modoDebug = false`, o módulo Debug informa explicitamente a ausência de metadados (não falha silenciosamente).
  - [x] Testes: dado um log com `modoDebug=true`, o `DebugInspector` recupera candidatos e score vencedor de uma decisão específica; com `modoDebug=false`, retorna indicação clara de dados indisponíveis.
- **Arquivos envolvidos:** `Debug/DebugInspector.cs` (novo), `Debug/IEventBusSubscriber.cs` (reuso do padrão de Stats)
- **Status:** ✅ Concluída

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---------|-----------------|-----------|
  | 2026-07-31 | Confirmado no `.sln` que o projeto `Debug` já era referenciado (`src\Debug\Debug.csproj`) mas a pasta não existia fisicamente (débito L10). Lido `Stats/IEventBusSubscriber.cs` (Tarefa 6.1) para reusar exatamente o mesmo padrão de assinatura read-only. Lido `MatchEngine/UtilityAI/UtilityAIDecisionSystem.cs` (método `CriarMetadata`) e `MatchEngine/MatchController.cs` (`MesclarMetadataDebug`) para confirmar as chaves reais publicadas em `EventoDePartida.Metadata` quando `modoDebug=true`: `candidatos` (lista de `{acao, score}`), `acao_escolhida`, `score_vencedor`, `fatores_dominantes`, `atributo_chave` — nenhuma chave inventada. | Design alinhado ao que já é publicado desde a Sprint 5, sem inventar contrato novo. |
  | 2026-07-31 | Criado `src/Debug/Debug.csproj` (mesmas `ProjectReference` de `Stats`: Core, Season, MatchEngine) e `src/Debug/IEventBusSubscriber.cs` (cópia fiel do padrão de `Stats`). Criado `src/Debug/DebugInspector.cs`: assina `IEventBus` (`Subscribe`/`Unsubscribe`) e apenas acumula `EventoDePartida` recebidos — nunca acessa `MatchState`. Expõe `ModoDebugAtivo` (true se ao menos um evento acumulado carrega a chave `candidatos`) e métodos de consulta (`ConsultarTodasDecisoes`, `ConsultarPorJogador`, `ConsultarPorTick`, `ConsultarPorTipoAcao`), todos retornando `DebugConsultaResultado` — um wrapper com `Disponivel`/`Mensagem`/`Decisoes` que torna explícita a ausência de dados quando `modoDebug=false`, em vez de retornar lista vazia silenciosamente. | Módulo Debug read-only funcional, reaproveitando o padrão de `Stats` (RF-22, RN-09). |
  | 2026-07-31 | Adicionada `ProjectReference` para `src\Debug\Debug.csproj` em `tests/Tests.csproj` (mesmo padrão da Tarefa 6.1 para `Stats`). Criado `tests/Debug/DebugInspectorTests.cs` (9 testes): decisão com `modoDebug=true` recupera candidatos e score vencedor; filtro por jogador, por tick e por tipo de ação (case-insensitive); log sem metadata de debug retorna `Disponivel=false` com mensagem explícita em `ConsultarTodasDecisoes` e `ConsultarPorJogador`; `ModoDebugAtivo` falso sem nenhum evento acumulado; `Unsubscribe` interrompe a acumulação de novos eventos. | 9 testes novos, todos verdes. |
  | 2026-07-31 | `dotnet build tests/Tests.csproj` sem erros (nenhum warning novo). `dotnet test tests/Tests.csproj --filter "FullyQualifiedName~Debug"` → 27/27 verdes (9 novos desta tarefa + testes de arquitetura pré-existentes que casam com o filtro `Debug`). **`dotnet build FutSimulator.sln` completo agora compila com sucesso (0 erros)** — confirma que a criação de `src/Debug/Debug.csproj` resolveu definitivamente o débito L10 registrado em `docs/governance/lessons.md`. `dotnet test tests/Tests.csproj` completo → 805 aprovados / 20 falhas — mesmas 20 falhas pré-existentes (calibração `FoulDetector`/`OffsideDetector`/`PenaltyResolver` + aging debt `Draft`/`TeamIdentity`); nenhuma regressão introduzida pela Tarefa 6.4. | Nenhuma regressão; débito L10 resolvido; débito pré-existente inalterado. |

---

#### Tarefa 6.5 — Debug: Log de Eventos Legível (RF-29)

- **User Story:** Como **desenvolvedor/analista da partida**, quero um log de eventos formatado de forma legível (narrativa cronológica: minuto, tipo de evento, jogadores envolvidos, placar corrente), para que qualquer partida simulada possa ser auditada sem precisar inspecionar a estrutura bruta de `EventoDePartida` (RF-29, NFR-05).
- **Rastreabilidade:** RF-29, NFR-05
- **Estimativa:** **P** (2 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefa 6.4 (módulo Debug já estruturado)
- **Critérios de Aceite:**
  - [x] `EventLogFormatter` converte a lista de `EventoDePartida` em texto legível ordenado por tempo de jogo (formato: `[45' 1T] Gol — Jogador X (Clube Y) | Placar: 1x0`).
  - [x] Cobre todos os tipos de evento existentes até a Sprint 5 (Gol, Falta, CartaoAmarelo, CartaoVermelho, Impedimento, Escanteio, Lateral, TiroDeMeta, Penalti, InicioProrrogacao, FimProrrogacao, InicioPenaltis, FimPenaltis, Defesa).
  - [x] Testes: log fixture com eventos variados produz saída textual esperada, na ordem correta; evento desconhecido (enum futuro) não quebra o formatter — usa fallback genérico.
- **Arquivos envolvidos:** `Debug/EventLogFormatter.cs` (novo)
- **Status:** ✅ Concluída

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---------|-----------------|-----------|
  | 2026-07-31 | Lidos `Debug/DebugInspector.cs`/`IEventBusSubscriber.cs` (Tarefa 6.4), `MatchEngine/TipoEvento.cs` (23 valores de enum), `MatchEngine/EventoDePartida.cs` (campos disponíveis: apenas IDs brutos, sem nomes de jogador/clube) e `MatchEngine/Clock.cs`. Confirmado em `MatchController.cs` que `TimestampTick` = `TempoDecorridoSegundos * 1000L` para eventos de jogo corrido, mas `TempoRealSegundos * 1000L` (base diferente, sem reset) para eventos de prorrogação/pênaltis — decisão: usar tags "PROR"/"PEN" em vez de "1T"/"2T" para esses casos, já que a base de tempo diverge. Confirmado também que `ClubeId` é `null` e `Descricao` não menciona sempre "mandante"/"visitante" (ex.: gol de pênalti em `RulesEngine.cs`/`KnockoutRulesHandler.cs`) — decisão: reaproveitar `Descricao` (já narrativa, criada desde a Sprint 4) em vez de reconstruir do zero, pois o formatter não tem acesso a nomes de jogador/clube (RN-06/RN-09). | Design alinhado ao dado real disponível, sem inventar resolução de nomes inexistente. |
  | 2026-07-31 | Criado `src/Debug/EventLogFormatter.cs`: método estático `Formatar(IEnumerable<EventoDePartida>)` ordena por `TimestampTick`, deriva minuto/tag (1T/2T/PROR/PEN) do timestamp, mapeia todos os 23 valores de `TipoEvento` para rótulo pt-BR (com fallback genérico `tipo.ToString()` para valores futuros de enum via `default` do `switch`), e mantém placar corrente: usa `Metadata["placar_mandante"/"placar_visitante"]` como fonte autoritativa quando disponível (modoDebug=true), com fallback por heurística de texto em `Descricao` ("mandante"/"visitante") quando não disponível — documentado como limitação conhecida quando nenhuma das duas fontes permite identificar o lado do gol (ex.: pênalti em jogo corrido). | Formatter funcional, reaproveitando `Descricao` e metadados já publicados, sem acessar `MatchState`. |
  | 2026-07-31 | Criado `tests/Debug/EventLogFormatterTests.cs` (14 testes): formato exato do exemplo do critério de aceite (`[45' 1T] Gol — ... | Placar: 1x0`); tag 2T no início do segundo tempo; ordenação independente da ordem de entrada; placar via metadata autoritativo; placar via heurística de texto; gol sem indicação de lado não quebra e mantém placar; 17 casos via `[Theory]` cobrindo todos os rótulos de `TipoEvento`; tags PROR/PEN para prorrogação/pênaltis; tipo de evento futuro (enum cast `9999`) não quebra o formatter (fallback genérico); lista vazia retorna string vazia; `null` lança `ArgumentNullException`. | 14 testes novos (28 casos incluindo `[Theory]`), todos verdes. |
  | 2026-07-31 | `dotnet test tests/Tests.csproj --filter "FullyQualifiedName~Debug"` → 55/55 verdes (28 casos desta tarefa + 27 pré-existentes da Tarefa 6.4/arquitetura). `dotnet test tests/Tests.csproj` completo → 833 aprovados / 20 falhas — mesmas 20 falhas pré-existentes (calibração `FoulDetector`/`OffsideDetector`/`PenaltyResolver` + aging debt `Draft`/`TeamIdentity`); nenhuma regressão introduzida pela Tarefa 6.5. | Nenhuma regressão; débito pré-existente inalterado. |

---

### [DETERMINISMO E PERFORMANCE]

#### Tarefa 6.6 — Suite de Testes Determinísticos: Replay (ADR-008, NFR-04)

- **User Story:** Como **equipe de qualidade**, quero uma suíte de testes que, dado o mesmo `matchSeed` + configuração + entradas, execute a mesma partida duas vezes e valide que o log de `EventoDePartida` é byte-a-byte idêntico entre as execuções, para garantir o determinismo total exigido pela arquitetura (RN-30, NFR-04, ADR-008).
- **Rastreabilidade:** RN-30, NFR-04
- **Estimativa:** **G** (5 pontos) | Atribuição: Dev 1
- **Dependências:** Sprint 5 (Match Engine completa e integrada)
- **Critérios de Aceite:**
  - [x] Suite `DeterminismoReplayTests` roda N partidas completas (mínimo 20, seeds variados) duas vezes cada, comparando o log de eventos completo (não apenas o placar final).
  - [x] Comparação de eventos usa a técnica correta para tipos com coleções não-value-equatable (`governance/lessons.md`, L9) — comparação campo a campo, nunca `Assert.Equal` direto em tipos com `Dictionary`.
  - [x] Cobre cenários de mata-mata (prorrogação + pênaltis) para validar determinismo também nesses fluxos (Sprint 5, T5.9).
  - [x] Testes: mesma seed → log idêntico; seeds diferentes → logs diferentes (controle negativo, evita falso positivo de suite que sempre passa).
- **Arquivos envolvidos:** `Tests/MatchEngine/DeterminismoReplayTests.cs` (novo, complementa `DeterminismoTests.cs` existente da Sprint 4)
- **Status:** ✅ Concluída

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---------|-----------------|-----------|
  | 2026-07-31 | Criado `tests/MatchEngine/DeterminismoReplayTests.cs`: helper `AssertLogsIdenticos` compara `EventoDePartida` campo a campo (TimestampTick, Tipo, AutorId, AlvoId, ClubeId, PosX, PosY, Descricao) e trata `Metadata` separadamente via `AssertMetadataEquivalente` (comparação de conteúdo do `Dictionary`, chave a chave — nunca `Assert.Equal` direto no struct completo, L9). `[Theory]`/`[MemberData(nameof(SeedsVariadas))]` com 20 seeds variadas (pequenas, grandes, sequenciais) executa cada partida de tempo normal duas vezes e valida log completo idêntico. Cenário de mata-mata: `KnockoutRules(TemProrrogacao: true, TemPenaltis: true)` com `[Theory]`/5 seeds, mesma comparação campo a campo; teste dedicado (`AoMenosUmaSeedAtivaProrrogacaoOuPenaltis`) confirma que ao menos uma seed realmente ativa `InicioProrrogacao`/`InicioPenaltis` (evita suíte que nunca exercita o fluxo sob teste). Dois testes de controle negativo (tempo normal e mata-mata): seeds diferentes → assinaturas de log distintas. | 28 testes novos, todos verdes. |
  | 2026-07-31 | **Bug de fixture descoberto e corrigido durante a implementação (não é bug de engine):** primeira execução da suite de mata-mata falhou em 3/5 seeds com `ClubeId diverge` em índices tardios do log (eventos de escanteio/tiro de meta/gol, que carregam `ClubeId`). Causa raiz: o helper `CriarSetupPartida` (mesmo padrão de `DeterminismoTests.cs` da Sprint 4) gera `MandanteId`/`VisitanteId` via `ClubeParticipanteId.New()` (`Guid.NewGuid()`, não-determinístico) a cada chamada — como o teste chama o helper duas vezes (uma por "execução"), cada execução recebia GUIDs de clube diferentes, mascarando o determinismo real da Match Engine com uma divergência artificial da fixture. Corrigido adicionando parâmetros opcionais `mandanteId`/`visitanteId` ao helper; os testes de "mesma seed, duas execuções" agora geram os IDs uma única vez e os reutilizam nas duas chamadas. Após a correção, as 5 seeds de mata-mata passaram a 5/5 verdes. Este latent bug já existia (não introduzido por mim) em `DeterminismoTests.cs`/`KnockoutRulesHandlerTests.cs`, mas só se manifestava com baixa probabilidade em partidas de tempo normal curtas; partidas de mata-mata (mais longas, mais eventos de bola parada) o expõem com frequência muito maior. Não fazia parte do escopo da Tarefa 6.6 corrigir os arquivos pré-existentes — registrado em `lessons.md` para referência futura. | Suite de mata-mata corrigida: 5/5 verdes; nenhuma alteração em código de produção. |
  | 2026-07-31 | `dotnet test tests/Tests.csproj --filter "FullyQualifiedName~DeterminismoReplayTests"` → 28/28 verdes. `dotnet test tests/Tests.csproj` completo → **872 aprovados / 9 falhas** (mesmas 9 falhas pré-existentes: Draft ×6, TeamIdentity ×1, `IATeamIdentityGenerator` ×2 — débito das Tarefas 6.11/6.12, fora do escopo desta tarefa) / 881 total = 844 baseline + 28 testes novos desta tarefa. Nenhuma regressão introduzida. | Baseline preservado; 28 testes novos, todos verdes. |

---

#### Tarefa 6.7 — Testes de Replay: Execução Sequencial vs. Paralela (ADR-005)

- **User Story:** Como **equipe de qualidade**, quero validar que a execução sequencial e a execução paralela (`Task.WhenAll`, se ativado) de uma rodada de partidas produzem exatamente o mesmo resultado agregado, para garantir que a eventual paralelização (ADR-005) nunca introduz não-determinismo (RN-30).
- **Rastreabilidade:** RN-30, ADR-005
- **Estimativa:** **M** (3 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefa 6.6 (suite de determinismo já validada em execução única)
- **Critérios de Aceite:**
  - [x] Teste roda uma rodada de N partidas (seeds independentes por partida via derivação de sub-stream, `governance/lessons.md` L2) sequencialmente e depois em paralelo, comparando os `MatchResult` agregados.
  - [x] Confirma que cada partida deriva seu `matchSeed` de forma independente da ordem de execução (pré-condição já estabelecida na Sprint 2, L2 — apenas validada aqui no contexto de paralelismo real).
  - [x] Testes: 10 partidas sequenciais vs. 10 em paralelo → mesmos resultados; nenhuma partida compartilha estado mutável entre execuções paralelas (sem race condition).
- **Arquivos envolvidos:** `Tests/MatchEngine/ReplayParaleloTests.cs` (novo)
- **Status:** ✅ Concluída

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---------|-----------------|-----------|
  | 2026-08-01 | Lido `tests/MatchEngine/DeterminismoReplayTests.cs` (Tarefa 6.6, dependência direta) para reaproveitar a técnica de comparação campo a campo de `EventoDePartida` (L9) e o cuidado de fixar `mandanteId`/`visitanteId` entre execuções. Lido `src/Season/MatchSetupService.cs` (linhas 59-67) para confirmar a implementação real de L2: `matchSeed` é derivado via `seasonEngine.Derive($"match_{partidaIndex}")` seguido de duas chamadas `NextInt` no engine derivado — dependente exclusivamente do índice da partida e da seed mestre, nunca de estado mutável ou da ordem/momento da chamada. Confirmado em `src/Core/RandomEngine.cs` que `Derive()` não consome/muta `_random` (usa apenas HMACSHA256 local sobre `_seed` + `contextKey`), portanto é seguro chamar `Derive()` concorrentemente sobre a mesma instância a partir de múltiplas threads — pré-condição estrutural que viabiliza a paralelização segura da ADR-005. | Design fundamentado no algoritmo de produção real de L2, sem inventar mecanismo novo. |
  | 2026-08-01 | Criado `tests/MatchEngine/ReplayParaleloTests.cs`: helper `DerivarMatchSeed` replica fielmente o algoritmo de `MatchSetupService.PrepararPartida`; `CriarMatchRandomEngine` deriva o `IRandomEngine` que efetivamente conduz a partida como função pura do `matchSeed` de 64 bits (nunca de estado externo compartilhado). Confirmado que não existe hoje nenhum `MatchRunner`/infraestrutura de execução paralela de rodada em `src/` — decisão (alinhada à orientação da tarefa) de escrever o teste usando `Task.Run`/`Task.WhenAll` diretamente sobre `MatchEngineService.ExecutarPartida` já existente, sem criar infraestrutura de produção nova (ADR-005: paralelização "se ativado", não obrigatória nesta sprint). Cada partida usa `EventBusSpy`/`IRandomEngine` próprios (nunca compartilhados entre tasks) e `mandanteId`/`visitanteId` fixos por índice gerados uma única vez, mesmo cuidado de fixture da Tarefa 6.6. | Suite pronta reaproveitando `MatchEngineService` sem infraestrutura nova. |
  | 2026-08-01 | Implementados 3 testes: (1) `ExecutarRodada_SequencialEParalela_ProduzemMesmosResultadosAgregados` — 10 partidas sequenciais vs. 10 em paralelo (`Task.WhenAll`), compara `matchSeed`, `PlacarFinal`, `TotalTicksExecutados`, `MotivoEncerramento` e o log completo de eventos (campo a campo, `Metadata` por conteúdo — L9) de cada partida, além do total agregado de gols da rodada; (2) `DerivarMatchSeed_IndependeDaOrdemDeExecucao` — deriva os 10 `matchSeed` em ordem crescente, decrescente e concorrente (`Task.WhenAll`) a partir de instâncias distintas com a mesma seed mestre, confirmando que o valor por índice é idêntico independentemente da ordem/paralelismo real de chamada, com controle negativo de que as seeds entre partidas diferentes não colidem; (3) `ExecutarRodada_Paralela_RepetidaMultiplasVezes_SemRaceCondition` — repete a rodada paralela 5 vezes e compara cada repetição (seed, placar, log completo) contra um baseline sequencial único, evidenciando ausência de race condition/estado mutável compartilhado entre execuções paralelas. | 3 testes novos, todos verdes. |
  | 2026-08-01 | `dotnet test tests/Tests.csproj --filter "FullyQualifiedName~ReplayParaleloTests"` → 3/3 verdes. `dotnet test tests/Tests.csproj` completo → **875 aprovados / 9 falhas** — mesmas 9 falhas pré-existentes já documentadas na Tarefa 6.6 (Draft ×6: `DraftElencoTests`, `DraftOrchestratorTests` ×3, `DraftDeterminismTests`; TeamIdentity ×1: `TeamIdentityTests.TeamIdentity_Equality_SameValues_AreEqual`; `IATeamIdentityGenerator` ×2 — débito das Tarefas 6.11/6.12, fora do escopo desta tarefa), confirmadas uma a uma via `dotnet test` completo com listagem de `[FAIL]`. Nenhuma regressão introduzida pela Tarefa 6.7. | Baseline preservado (872 → 875, +3 testes novos); nenhuma regressão. |

---

#### Tarefa 6.8 — Benchmark de Performance: Rodada de 10 Partidas ≤5s (NFR-01)

- **User Story:** Como **equipe de qualidade**, quero medir o tempo de execução de uma rodada de 10 partidas completas sem renderização, para confirmar que a Match Engine atende ao orçamento de performance definido (NFR-01: ≤5s) antes de avançar para as sprints de Competition System e Full Season Loop.
- **Rastreabilidade:** NFR-01
- **Estimativa:** **M** (3 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefa 6.7 (execução paralela validada, caso necessário para atingir o orçamento)
- **Critérios de Aceite:**
  - [x] Benchmark automatizado (`Stopwatch` em teste de integração) mede o tempo de 10 partidas completas (90min + eventuais prorrogação/pênaltis) sem qualquer renderização.
  - [x] Benchmark sequencial atingiu ≤5s (1039ms) — paralelização não precisou ser ativada em produção; nenhum `MatchRunner.cs` novo foi criado.
  - [x] Resultado do benchmark documentado no `iteration_6.md` com os números medidos, ambiente (`dotnet --info` resumido) e decisão tomada (sequencial suficiente).
  - [x] Testes: benchmark roda de forma determinística (mesmas seeds) para permitir comparação entre execuções futuras.
- **Arquivos envolvidos:** `Tests/MatchEngine/PerformanceBenchmarkTests.cs` (novo)
- **Status:** ✅ Concluída

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---------|-----------------|-----------|
  | 2026-08-01 | Grep confirmou que nenhum `.csproj` do repositório referencia `BenchmarkDotNet` — decisão de usar `Stopwatch` simples em teste de integração (opção explicitamente permitida pelo critério de aceite), sem adicionar dependência nova. Lido `tests/MatchEngine/ReplayParaleloTests.cs` (Tarefa 6.7, dependência direta) para reaproveitar integralmente o padrão de fixture (derivação de `matchSeed` via `seasonEngine.Derive($"match_{partidaIndex}")`, L2; `mandanteId`/`visitanteId` fixos por índice para não mascarar determinismo com GUIDs não-determinísticos de `ClubeParticipanteId.New()`). | Design reaproveitando integralmente a fixture já validada, sem inventar mecanismo novo. |
  | 2026-08-01 | Criado `tests/MatchEngine/PerformanceBenchmarkTests.cs`: (1) `Benchmark_RodadaDe10Partidas_Sequencial_MedeTempoTotal` — executa 10 partidas completas sequencialmente via `MatchEngineService.ExecutarPartida` com `InProcessEventBus` (sem nenhum assinante de renderização/apresentação, `modoDebug=false` padrão), mede com `Stopwatch` e falha explicitamente se o tempo total exceder o orçamento NFR-01 de 5s; (2) `Benchmark_RodadaDe10Partidas_Paralela_MedeTempoTotal_Informativo` — mede a mesma rodada via `Task.WhenAll` (reaproveitando ADR-005/Tarefa 6.7) apenas como referência informativa para o futuro, já que não é necessária para bater a meta; (3) `Benchmark_MesmasSeeds_ProduzResultadoAgregadoIdentico_EntreExecucoes` — roda a rodada completa duas vezes com a mesma seed mestre e confirma que o total agregado de eventos e de gols é idêntico entre as duas execuções, validando o determinismo do benchmark para comparação entre execuções futuras (critério de aceite 4). | 3 testes novos. |
  | 2026-08-01 | `export PATH=$PATH:/home/davi/.dotnet` (SDK instalado mas fora do `PATH` padrão do ambiente). `dotnet --info` resumido: **.NET SDK 8.0.423** (Runtime: ubuntu 24.04, RID linux-x64, ambiente de execução do benchmark — WSL2/Linux, não a máquina de produção final, mas suficiente como referência relativa). `dotnet test tests/Tests.csproj --filter "FullyQualifiedName~PerformanceBenchmarkTests" --logger "console;verbosity=detailed"` → 3/3 verdes. **Resultado medido: rodada sequencial de 10 partidas completas = 1039ms** (orçamento NFR-01: 5000ms) — **20,8% do orçamento, ampla margem**. Rodada paralela (`Task.WhenAll`, informativo) = 115ms. **Decisão: sequencial é suficiente — paralelização em produção não foi ativada.** Nenhum `MatchRunner.cs` foi criado, conforme a orientação da tarefa de só criar essa infraestrutura se o sequencial realmente não batesse a meta. | NFR-01 confirmado com folga (1039ms << 5000ms); decisão registrada. |
  | 2026-08-01 | `dotnet test tests/Tests.csproj` completo → **878 aprovados / 9 falhas** — mesmas 9 falhas pré-existentes já documentadas nas Tarefas 6.6/6.7 (Draft ×6: `DraftElencoTests`, `DraftOrchestratorTests` ×3, `DraftDeterminismTests`; TeamIdentity ×1: `TeamIdentityTests.TeamIdentity_Equality_SameValues_AreEqual`; `IATeamIdentityGenerator` ×2 — débito das Tarefas 6.11/6.12, fora do escopo desta tarefa). Nenhuma regressão introduzida pela Tarefa 6.8 (875 → 878, +3 testes novos, todos verdes). | Baseline preservado; nenhuma regressão. |

---

#### Tarefa 6.9 — Validação de Encapsulamento: MatchState Não Vaza Fora do Módulo (RN-06)

- **User Story:** Como **arquiteto**, quero um teste de reflexão que confirme que `MatchState` e demais tipos internos da Match Engine nunca são alcançáveis fora do módulo `MatchEngine` — nem diretamente, nem através dos novos módulos `Stats` e `Debug` introduzidos nesta sprint — para preservar a garantia estrutural já validada na Sprint 4 (Tarefa 8g).
- **Rastreabilidade:** RN-06
- **Estimativa:** **P** (2 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefas 6.1 e 6.4 (módulos Stats e Debug já criados)
- **Critérios de Aceite:**
  - [x] Teste de reflexão (extensão do já existente na Sprint 4) varre os assemblies `Stats` e `Debug` e confirma que nenhum tipo público desses módulos expõe ou referencia `MatchState`, `PlayerState`, `BallState` ou qualquer tipo `internal` do `MatchEngine`.
  - [x] Confirma que `Stats` e `Debug` consomem exclusivamente `EventoDePartida` (tipo público) via `IEventBus`.
  - [x] Testes: teste falha propositalmente se um tipo `internal` for exposto (mutante de verificação) e depois é corrigido para confirmar que o teste real está ativo.
- **Arquivos envolvidos:** `tests/Architecture/EncapsulamentoTests.cs` (novo)
- **Status:** ✅ Concluída

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---------|-----------------|-----------|
  | 2026-08-01 | Lido o teste de encapsulamento da Sprint 4 (Tarefa 8g): não existe um arquivo `EncapsulamentoTests.cs` dedicado — a nota de implementação da Tarefa 8 (`iteration_4.md`, linha 349) registra explicitamente que os testes de reflexão ficaram em `tests/MatchEngine/MatchEngineServiceTests.cs` (métodos `Encapsulamento_TiposInternos_NaoSaoPublicos` e `Encapsulamento_ApenasTiposPermitidos_SaoPublicos`) para evitar duplicação de fixture. Confirmado nessa lista que `BallState`/`PlayerState` são **intencionalmente públicos** (parte da fachada `MatchSnapshot`/`PerceptionContext`, Tarefa 8g) — apenas `MatchState` (estado mutável interno do tick loop) e os demais tipos de execução (`MatchController`, `PerceptionSystem`, `MovementEngine`, `BallEngine`, `RulesEngine`, `PlaceholderDecisionSystem`, `IDecisionSystem`) são `internal`. Lido também `tests/Architecture/StatsEncapsulamentoTests.cs` (já existente, criado na Tarefa 6.1) para reaproveitar o mesmo padrão de reflexão sobre assinaturas de métodos/propriedades/campos públicos. Lido `src/Debug/DebugInspector.cs`, `src/Debug/EventLogFormatter.cs`, `src/Debug/IEventBusSubscriber.cs` e `src/Stats/*.cs` para confirmar a superfície pública real de ambos os módulos — nenhum referencia `BallState`/`PlayerState`/`MatchSnapshot`/`PerceptionContext` hoje, apenas `EventoDePartida` via `IEventBus.Subscribe`. | Decisão de criar `tests/Architecture/EncapsulamentoTests.cs` como arquivo novo e consolidado (conforme nomenclatura pedida na tarefa), sem duplicar a lógica já validada em `MatchEngineServiceTests.cs`/`StatsEncapsulamentoTests.cs` — apenas reaproveitando o mesmo padrão de reflexão. |
  | 2026-08-01 | Criado `tests/Architecture/EncapsulamentoTests.cs` com 6 testes: (1) `MatchEngine_MatchState_EInternal` — confirma que `MatchState` continua `internal` (âncora de regressão da garantia estrutural da Sprint 4, RN-06); (2) `Stats_NenhumTipoPublicoReferenciaTipoInternalDoMatchEngine` e (3) `Debug_NenhumTipoPublicoReferenciaTipoInternalDoMatchEngine` — via helper comum `AssertNenhumTipoPublicoExpoeTiposProibidos`, varrem todos os tipos públicos de `Stats`/`Debug` e verificam que nenhum método, propriedade ou campo público expõe qualquer tipo não-público do assembly `MatchEngine` (generalização do padrão de `StatsEncapsulamentoTests.cs` para cobrir também `Debug`, conforme pedido pela tarefa); (4) `Stats_ConsomeExclusivamenteEventoDePartidaViaIEventBus` e (5) `Debug_ConsomeExclusivamenteEventoDePartidaViaIEventBus` — confirmam que o método `Subscribe` de `ClassificacaoCalculator`/`DebugInspector` recebe exclusivamente `IEventBus` como parâmetro; (6) `MatchState_NaoEAlcancavelPorNenhumTipoPublicoDeStatsOuDebug` — teste focado especificamente em `MatchState` (o tipo citado explicitamente no critério de aceite), reutilizando o mesmo helper com um conjunto restrito a apenas esse tipo. Decisão de não incluir `PlayerState`/`BallState` na lista de "tipos internos proibidos" genérica, pois eles são públicos por design (ver linha acima) — mantidos fora do escopo de "vazamento", e confirmado por grep que `Stats`/`Debug` de fato não os referenciam. | 6 testes novos criados. |
  | 2026-08-01 | **Mutante de verificação (evidência de que o teste está ativo, não vazio):** 1ª tentativa — criado tipo público em `Debug` referenciando `FutSimulator.MatchEngine.MatchState` diretamente: falhou em **tempo de compilação** (`CS0122: 'MatchState' is inaccessible due to its protection level`), pois o projeto `Debug.csproj` não tem `InternalsVisibleTo` do `MatchEngine` — evidência estrutural adicional de que o encapsulamento é garantido até por barreira do compilador, não só por convenção. Para exercitar a barreira em tempo de execução (o que o teste de reflexão realmente valida), o mutante foi refeito: (a) `MatchState` temporariamente tornado `public` em `src/MatchEngine/MatchState.cs` (`sed` pontual); (b) criado `src/Debug/MutanteVazamentoTemporario.cs` com um método público `Expor(): MatchState?` simulando o vazamento real que o teste deve pegar. `dotnet test --filter EncapsulamentoTests` → **3 testes falharam conforme esperado**: `MatchEngine_MatchState_EInternal` (âncora quebrada), `MatchState_NaoEAlcancavelPorNenhumTipoPublicoDeStatsOuDebug` (`Assert.DoesNotContain` encontrou `MatchState` no retorno de `Expor`) e, como efeito colateral esperado, `StatsEncapsulamentoTests.Stats_ConsomeExclusivamenteEventoDePartidaViaIEventBus` (que também checa `matchStateType!.IsPublic == false`). Confirmado que o teste real está ativo e não é um "teste vazio que sempre passa". Revertido `MatchState.cs` (`sed` inverso, de volta a `internal sealed class`) e removido `src/Debug/MutanteVazamentoTemporario.cs`. | Mutante confirmou que o teste de reflexão pega vazamento real; revertido integralmente, nenhum resíduo no código de produção. |
  | 2026-08-01 | `dotnet test tests/Tests.csproj --filter "FullyQualifiedName~EncapsulamentoTests"` → 8/8 verdes (6 novos de `EncapsulamentoTests` + os 2 já existentes de `StatsEncapsulamentoTests`, ambos no mesmo diretório `tests/Architecture/`). `export PATH=$PATH:/home/davi/.dotnet` (SDK fora do `PATH` padrão do ambiente). `dotnet test tests/Tests.csproj` completo → **884 aprovados / 9 falhas** — mesmas 9 falhas pré-existentes já documentadas nas Tarefas 6.6/6.7/6.8 (Draft ×6, TeamIdentity ×1, `IATeamIdentityGenerator` ×2 — débito das Tarefas 6.11/6.12, fora do escopo desta tarefa). Nenhuma regressão introduzida pela Tarefa 6.9 (878 → 884, +6 testes novos, todos verdes). | Baseline preservado; RN-06 validada estruturalmente para os módulos `Stats` e `Debug` desta sprint. |
  | 2026-08-01 | **Correção de 2 blockers 🔴 do Code Review**: (1) `AssertNenhumTipoPublicoExpoeTiposProibidos` filtrava tipos públicos com `t.IsPublic`, que é `false` para classes aninhadas públicas (`IsNestedPublic`) — um tipo aninhado público vazando `MatchState`/`PlayerState`/`BallState` passaria despercebido. Corrigido trocando o filtro para `t.IsVisible` (cobre público de topo + aninhado público acessível externamente). (2) A varredura de reflexão cobria apenas `GetMethods`/`GetProperties`/`GetFields`, ignorando `GetConstructors()` — um construtor público recebendo um tipo proibido vazaria sem detecção; além disso, a comparação `Assert.DoesNotContain(tipo, tiposProibidos)` era por igualdade exata de `Type`, não pegando `List<MatchState>`, `MatchState[]` etc. Corrigido adicionando varredura de `GetConstructors(BindingFlags.Public \| Instance \| DeclaredOnly)` e extraindo a lógica de comparação para um novo helper recursivo `AssertTipoNaoContemTipoProibido(Type, HashSet<Type>)`, que trata o tipo direto, `IsArray`/`GetElementType()` e `IsGenericType`/`GetGenericArguments()` de forma unificada (elimina duplicação entre métodos/propriedades/campos/construtores). **3 testes de regressão adicionados** em `EncapsulamentoTests.cs`, reaproveitando o padrão de "fixture de vazamento" (em vez do mutante temporário via `sed`, usados tipos aninhados fixos e permanentes no próprio arquivo de teste — `ContainerComTipoAninhadoVazador.Vazador` e `ClasseComConstrutorVazador` — já que a demonstração aqui é sobre o helper genérico, não sobre `MatchState` especificamente): `AssertNenhumTipoPublicoExpoeTiposProibidos_PegaVazamentoEmTipoAninhadoPublico` (prova Blocker 1: tipo aninhado público vazando `TipoProibidoDeTeste`), `AssertNenhumTipoPublicoExpoeTiposProibidos_PegaVazamentoEmConstrutor` (prova Blocker 2: construtor público vazando), `AssertTipoNaoContemTipoProibido_PegaVazamentoEmTipoGenerico` (prova Blocker 2: `List<T>`, `T[]` e tipo direto). `dotnet test --filter EncapsulamentoTests` → 11/11 verdes (8 anteriores + 3 novos). `dotnet test tests/Tests.csproj` completo → **896 aprovados / 0 falhas** (baseline pós-Tarefas 6.11/6.12 de 893/893 + 3 testes novos, nenhuma regressão). | Blockers corrigidos; cobertura de reflexão agora inclui tipos aninhados públicos, construtores e tipos genéricos/array; 896/896 verde. |
  | 2026-08-02 | **Correção de gap 🟡 do Bug Finder**: `AssertTipoNaoContemTipoProibido` desembrulhava tipo direto, array e genérico, mas não `delegate` — um `event` público tipado com um delegate customizado não-genérico (ex.: `public delegate void Handler(MatchState s); public event Handler OnAlgo;`) vazaria um tipo proibido através do parâmetro do método `Invoke()` gerado pelo compilador para o delegate, sem ser pego, já que o próprio tipo delegate não é array, genérico, nem igual por identidade ao tipo proibido. Corrigido adicionando um bloco `if (typeof(Delegate).IsAssignableFrom(tipo))` que recursa em `tipo.GetMethod("Invoke")`, verificando `ReturnType` e todos os `ParameterType`, no mesmo padrão já usado para array/genérico. Adicionados fixture `VazadorDelegate`/`ClasseComEventoVazador` e teste de regressão `AssertNenhumTipoPublicoExpoeTiposProibidos_PegaVazamentoEmDelegateDeEvento`, que falha sem a correção (evento tipado com `VazadorDelegate` não é pego) e passa com ela. Confirmado que hoje isso não era uma violação ativa no código de produção (nenhum `event` público real em `Stats`/`Debug`) — puramente fechamento de gap defensivo de cobertura do teste. `dotnet test --filter EncapsulamentoTests` → 12/12 verdes. `dotnet test tests/Tests.csproj` completo → **897 aprovados / 0 falhas** (896 → 897, +1 teste novo, nenhuma regressão). | Gap do Bug Finder fechado; helper de reflexão agora desembrulha também tipos `delegate`; 897/897 verde. |

---

### [CORREÇÕES PÓS-BUG FINDER — STATS MULTI-PARTIDA E CONCORRÊNCIA]

#### Correção — 4 bugs em `Stats` (Tarefas 6.1-6.3): corrupção sob concorrência e agregação assumindo "log de 1 partida"

- **Origem:** rodada de Bug Finder sobre o módulo `Stats/` (Tarefas 6.1-6.3), executada após o fechamento formal dessas tarefas. Reportou 4 bugs e recomendou tratar a causa raiz comum em vez de patches pontuais.
- **Causa raiz comum (bugs 2-4):** `EventoDePartida` não carregava nenhum identificador de partida. `EstatisticaAggregator`/`ClassificacaoCalculator`/`DebugInspector` são desenhados como `IEventBusSubscriber` de vida longa (assinam uma vez, acumulam para sempre — uso natural dado o design read-only de RN-09) — mas a lógica de agregação de `EstatisticaAggregator` assumia implicitamente "o log acumulado contém sempre exatamente 1 partida / 2 clubes", premissa que se rompe assim que o mesmo assinante sobrevive a múltiplas partidas de uma temporada (cenário já real e provado desde a Tarefa 6.7, `Task.WhenAll` de partidas paralelas).
- **Decisão estrutural:** adicionado um identificador de partida (`MatchId`, tipo `ulong`) a `EventoDePartida`, reaproveitando o `MatchSetupRequest.MatchSeed` já existente — descartada a alternativa de gerar um novo `Guid` por partida, pois `MatchSeed` já satisfaz exatamente o critério da lição L2 (`governance/lessons.md`): identificador estável e independente da ordem de execução, sem introduzir mecanismo de geração novo. `MatchId` foi adicionado como o **último parâmetro do construtor, com valor padrão `0`** (não como parâmetro obrigatório inserido no meio da assinatura) — decisão deliberada para não quebrar nenhum dos ~44 pontos de construção de `EventoDePartida` já existentes em produção e em testes (todos usam argumentos nomeados a partir de `autorId`); apenas os pontos de construção em produção (`MatchController.cs`, `RulesEngine.cs`, `BallEngine.cs`, `KnockoutRulesHandler.cs`, `Rules/SetPieceResolver.cs`) foram atualizados para propagar `state.MatchId` (ou `matchId` threaded como parâmetro em `SetPieceResolver`, que não recebe `MatchState` diretamente). `MatchState` ganhou a propriedade `MatchId`, populada em `MatchState.Criar` a partir de `request.MatchSeed`.
- **Bug 1 (🔴 corrupção sob concorrência):** `EstatisticaAggregator._eventosAcumulados` (`List<EventoDePartida>`), `ClassificacaoCalculator._classificacoes`/`_golsAoVivo` (`Dictionary`) e `DebugInspector._eventosAcumulados` (`List<EventoDePartida>`) não eram thread-safe — publicação concorrente de eventos de múltiplas partidas rodando em paralelo (`Task.WhenAll`, já provado seguro/real na Tarefa 6.7) podia perder eventos/atualizações silenciosamente ou corromper a estrutura interna. **Corrigido com `lock` em torno de toda escrita e leitura consistente** (snapshot tomado sob lock antes de qualquer derivação) nas três classes — abordagem idiomática mais simples que uma estrutura concorrente dedicada, suficiente dado que a seção crítica é curta (um `Add`/incremento de dicionário por evento).
- **Bug 2 (🔴 gols contra errados com 3+ clubes/2+ partidas):** `DerivarEstatisticasClubes` calculava `GolsContra` como "soma do `GolsPro` de todos os outros clubes já vistos no log acumulado inteiro" — premissa correta apenas para exatamente 2 clubes/1 partida (o próprio comentário do código assumia isso). **Corrigido:** eventos agrupados por `MatchId` (`eventos.GroupBy(e => e.MatchId)`); dentro de cada grupo, cada gol soma `+1` de `GolsContra` apenas para os demais clubes que efetivamente participaram **daquela partida** (via `RegistrarGolContra()`, incremental — já existente em `EstatisticaClube` mas não utilizado antes), depois somado naturalmente entre partidas.
- **Bug 3 (🟠 minutos jogados travados em 90):** `DerivarEstatisticasJogadores` aplicava `duracaoTotalMinutos` (90) uma única vez por jogador ao final do processamento, nunca somando entre partidas. **Corrigido:** participação e minutos explícitos de substituição agora são rastreados por `(MatchId, JogadorId)`; o total de minutos de cada jogador é a soma dos minutos jogados em cada partida em que ele participou (explícito via substituição, ou `duracaoTotalMinutos` completo quando não houve substituição registrada naquela partida).
- **Bug 4 (🟡 posse perdida na fronteira entre partidas):** quando o log acumula eventos de 2+ partidas, `TimestampTick` reinicia do zero na partida seguinte — o delta entre o último evento da partida 1 e o primeiro evento `Posse` da partida 2 ficava negativo e o segmento era descartado silenciosamente (`if (ticks > 0)` nunca disparava para esse caso). **Corrigido:** a mudança de `MatchId` entre eventos consecutivos agora fecha explicitamente o segmento de posse pendente no **último evento da partida anterior** (nunca contra o primeiro evento da nova partida) e reinicia o marco zero de tempo para a partida seguinte.
- **Testes de regressão (6 novos, um por cenário reproduzido pelo Bug Finder + 2 para as demais classes protegidas):** `tests/Stats/EstatisticaAggregatorTests.cs` — `Subscribe_PublicacaoConcorrenteDeDezenasDeMilharesDeEventos_NenhumEventoPerdido` (40.000 eventos, 20 threads, `Parallel.For`), `DerivarEstatisticasClubes_LogComTresClubesEDuasPartidas_CalculaGolsContraPorConfrontoDireto`, `DerivarEstatisticasJogadores_MesmoJogadorEmDuasPartidas_SomaMinutosJogadosEntrePartidas`, `DerivarEstatisticasClubes_PosseCruzandoFronteiraDePartidaComTimestampReiniciado_ContabilizaCorretamente`; `tests/Stats/ClassificacaoCalculatorTests.cs` — `Subscribe_PublicacaoConcorrenteDeDezenasDeMilharesDeGols_NaoLancaExcecaoNemCorrompeEstadoInterno` (20.000 gols); `tests/Debug/DebugInspectorTests.cs` — `Subscribe_PublicacaoConcorrenteDeDezenasDeMilharesDeEventos_NenhumEventoPerdido` (20.000 eventos).
- **Ajuste de teste de regressão pré-existente:** `tests/MatchEngine/BugFixesRound2Tests.cs` localizava `SetPieceResolver.Resolver` via reflexão por assinatura exata de tipos — atualizado o array de tipos esperado (e o `Invoke`) para incluir o novo parâmetro `ulong matchId` no overload de 6 argumentos.
- **Preservação de critérios de aceite:** todos os critérios de aceite originais das Tarefas 6.1-6.5 permanecem satisfeitos — nenhuma assinatura pública de `Stats`/`Debug` mudou (apenas o construtor de `EventoDePartida` ganhou um parâmetro opcional com default), nenhuma regra de negócio pré-existente (RN-09, RN-06, RF-20, RF-28/29) foi alterada.
- **Validação:** `export PATH=$PATH:/home/davi/.dotnet && dotnet test tests/Tests.csproj --filter "FullyQualifiedName~Stats"` → 27/27 verdes. `dotnet test tests/Tests.csproj` completo → **903 aprovados / 0 falhas** (baseline 897/897 pós-Tarefa 6.9 + 6 testes novos desta correção, nenhuma regressão introduzida em nenhum dos 897 testes pré-existentes, incluindo a suíte de replay determinístico/paralelo das Tarefas 6.6/6.7 que exercitam `EventoDePartida`/`MatchState` diretamente).

---

#### Correção — Verificação pós-`MatchId`: posse zerada sob concorrência intercalada + risco de colisão de `MatchId` entre competições

- **Origem:** rodada de Bug Finder de verificação da correção estrutural acima (adição de `MatchId` a `EventoDePartida`/`MatchState`), executada sobre `EstatisticaAggregator.DerivarEstatisticasClubes` e `MatchSetupService.PrepararPartida`. Reportou 1 achado crítico e 1 achado médio.
- **🔴 Crítico — posse zerada sob concorrência real entre partidas intercaladas:** a correção do Bug 4 (acima) tratava apenas o caso em que o log tem partidas em **blocos sequenciais** (partida 1 termina, depois partida 2 começa), detectando a fronteira via mudança de `MatchId` entre eventos **consecutivos**. Sob concorrência real (`Task.WhenAll`, cenário já provado real/seguro pela Tarefa 6.7), eventos de `Posse` de partidas diferentes chegam **intercalados** no log compartilhado (A, B, A, B, ...) — nesse caso o `MatchId` muda a cada evento, então a lógica de "fechar segmento pendente na fronteira" disparava a cada evento, comparando o timestamp do evento atual (de uma partida) contra o marco zero da posse anterior (de outra partida, com sua própria base de tempo reiniciada do zero) — zerando ou corrompendo silenciosamente o cálculo. Reproduzido pelo Bug Finder: 2 partidas com posse claramente definida (esperado 60000/30000/40000/40000 ticks) → resultado real: 0 ticks para todos os 4 clubes. **Corrigido:** o cálculo de posse foi reescrito para agrupar os eventos por `MatchId` primeiro (`eventos.GroupBy(e => e.MatchId)`, mesmo padrão já usado para `GolsContra`) e processar cada grupo com seu **próprio estado local** de "clube com posse anterior"/"timestamp anterior" — nunca mais com estado global/compartilhado entre partidas, seja o log sequencial ou intercalado. O laço principal de `DerivarEstatisticasClubes` (que trata `Gol`/`Finalizacao`/`Escanteio`/`Falta`, sem dependência de estado entre eventos) foi mantido intacto; apenas a lógica de `Posse`, que dependia de estado, foi extraída para o novo laço agrupado por partida.
- **🟡 Médio — risco latente de colisão de `MatchId` entre competições:** `MatchSetupService.PrepararPartida` deriva `matchEngine = seasonEngine.Derive($"match_{partidaIndex}")` — se a mesma `seasonEngine` (mesma seed mestre) fosse reutilizada entre competições diferentes (ex.: Brasileirão, Copa do Brasil) com `partidaIndex` sobreposto (ambas usando índice 0 na primeira rodada), o `Derive` produziria o mesmo `MatchId`/`matchSeed` para partidas de competições distintas, reintroduzindo silenciosamente os bugs de agregação cross-partida. Não é uma falha ativa hoje (não existe ainda orquestração de calendário entre competições em produção que exercite esse caminho) — mitigação preventiva de baixo custo. **Corrigido:** adicionado parâmetro opcional `contextoId` (string, default `""`) a `IMatchSetupService.PrepararPartida`/`MatchSetupService.PrepararPartida`; quando não vazio, é prefixado à chave de derivação (`$"{contextoId}_match_{partidaIndex}"`). Comportamento de todos os chamadores existentes é inalterado (nenhum passa `contextoId` hoje, chave de derivação idêntica à anterior); nenhum tipo novo (`CompeticaoId`) foi introduzido — mantido como um parâmetro genérico de namespace/prefixo, suficiente para fechar o risco sem antecipar uma abstração de domínio ainda inexistente.
- **Testes de regressão:** `tests/Stats/EstatisticaAggregatorTests.cs` — `DerivarEstatisticasClubes_PosseDeDuasPartidasIntercaladasNoLog_ContabilizaCorretamentePorMatchId` (reproduz exatamente o cenário do Bug Finder: eventos de posse de 2 partidas em ordem intercalada 1,2,1,2,1,2; asserta 60000/30000/40000/40000 ticks isolados por `MatchId`). O teste pré-existente `DerivarEstatisticasClubes_PosseCruzandoFronteiraDePartidaComTimestampReiniciado_ContabilizaCorretamente` (caso sequencial, Bug 4 original) foi preservado sem alteração e continua verde com a nova implementação agrupada por `MatchId`.
- **Preservação de critérios de aceite:** nenhuma assinatura pública mudou de forma quebradora — `PrepararPartida` ganhou apenas um parâmetro opcional (`contextoId = ""`) ao final da assinatura, mesmo padrão já usado para `mandanteEhIA`/`visitanteEhIA`.
- **Validação:** `export PATH=$PATH:/home/davi/.dotnet && dotnet test tests/Tests.csproj --filter "FullyQualifiedName~Stats"` → 29/29 verdes. `dotnet test tests/Tests.csproj` completo → **904 aprovados / 0 falhas** (baseline 903/903 + 1 teste novo desta correção, nenhuma regressão).

---

#### Correção — Hardening preventivo: ordenação defensiva por `TimestampTick` em `DerivarEstatisticasClubes`

- **Origem:** achado 🟡 médio do Bug Finder (risco latente, não reprodutível em produção hoje): o `foreach (var evento in grupoPartida)` do cálculo de posse (dentro do agrupamento por `MatchId`) iterava na ordem de **chegada no log**, não ordenada por `TimestampTick`. Hoje não é explorável (cada partida roda em laço síncrono único, sem paralelismo interno que reordene eventos dentro de uma mesma partida), mas é um risco latente caso a função — pública e pura — venha a processar logs vindos de persistência, replay ou merge de múltiplas fontes, onde a ordem de chegada pode não coincidir com a ordem cronológica. Cenário de reprodução do Bug Finder: log de um único `MatchId` com eventos `Posse@0(A)`, `ApitoFinal@70000`, `Posse@30000(B)` **nessa ordem de chegada** (evento de fechamento antes do evento intermediário) — o clube B perdia os 40s de posse que deveria ter (resultado incorreto: A=30000, B=0; esperado: A=30000, B=40000).
- **Corrigido:** adicionado `.OrderBy(e => e.TimestampTick)` ao `foreach` interno do laço de posse agrupado por `MatchId`, em `EstatisticaAggregator.DerivarEstatisticasClubes` (`src/Stats/EstatisticaAggregator.cs`). Aproveitada a mesma alteração para materializar `eventosPorPartida` com `.ToList()` logo após o `GroupBy` (melhoria de eficiência barata também observada pelo Bug Finder, evitando a reenumeração dupla do `GroupBy` — um laço para posse, outro para gols contra — que hoje já ocorria; escopo mantido estrito, sem expandir além disso).
- **Preservação de critérios de aceite:** nenhuma assinatura pública mudou; nenhuma regra de negócio (RN-09, RN-06, RF-20) alterada; comportamento idêntico para o caso já coberto (log em ordem cronológica) — apenas passa a também produzir resultado correto quando a ordem de chegada diverge da ordem cronológica.
- **Teste de regressão:** `tests/Stats/EstatisticaAggregatorTests.cs` — `DerivarEstatisticasClubes_EventosDoMesmoMatchIdForaDeOrdemCronologicaNaChegada_ContabilizaCorretamente`, reproduzindo exatamente o cenário do Bug Finder (mesmo `MatchId`, `ApitoFinal@70000` chegando antes de `Posse@30000(B)` na lista); asserta A=30000, B=40000.
- **Validação:** `export PATH=$PATH:/home/davi/.dotnet && dotnet test tests/Tests.csproj --filter "FullyQualifiedName~Stats"` → 30/30 verdes. `dotnet test tests/Tests.csproj` completo → **905 aprovados / 0 falhas** (baseline 904/904 + 1 teste novo desta correção, nenhuma regressão).

---

#### Correção — `DebugInspector` sem isolamento por `MatchId` (🟠) + comparação de replay não valida `MatchId` (🟡)

- **Origem:** rodada de fechamento da Sprint 6 do Bug Finder, verificando se o padrão de isolamento por `MatchId` já corrigido em `EstatisticaAggregator`/`ClassificacaoCalculator` (correções acima) tinha sido propagado consistentemente para o restante da sprint. Reportou 2 achados: 1 alto em `Debug/`, 1 médio na suíte de replay.
- **🟠 Alto — `DebugInspector` mistura decisões de partidas concorrentes:** assim como `EstatisticaAggregator`/`ClassificacaoCalculator` antes da correção, um único `DebugInspector` assinado a duas partidas concorrentes (`Task.WhenAll`, Tarefa 6.7) acumula decisões com `MatchId` diferentes no mesmo `List<EventoDePartida>` protegido por lock — mas o `lock` resolve apenas corrupção de estrutura sob concorrência de threads, nunca a contaminação lógica entre partidas: `ConsultarPorTick(0)`, por exemplo, retornava decisões de AMBAS as partidas misturadas, sem nenhum parâmetro/método para filtrar por partida em toda a classe. **Corrigido:** adicionado parâmetro opcional `ulong? matchId = null` a `ConsultarTodasDecisoes`, `ConsultarPorJogador`, `ConsultarPorTick` e `ConsultarPorTipoAcao` (via novo helper privado `FiltrarPorPartida`, aplicado ao snapshot antes da derivação), preservando o comportamento de compatibilidade (sem `matchId`, consulta o log inteiro — mesmo comportamento de antes, para uso com uma única partida). Adicionado também `ConsultarPorPartida(ulong matchId)` como atalho nomeado para o caso de uso mais comum de inspeção por partida (equivalente a `ConsultarTodasDecisoes(matchId)`). `DecisaoDebugInfo` ganhou a propriedade `MatchId` (populada em `DerivarDecisoes` a partir de `EventoDePartida.MatchId`), para que o chamador possa confirmar a partida de origem de cada decisão retornada.
- **🟡 Médio — comparação estrutural de replay nunca validava `MatchId`:** o helper `AssertLogsIdenticos`, duplicado em `tests/MatchEngine/DeterminismoReplayTests.cs` e `tests/MatchEngine/ReplayParaleloTests.cs`, comparava `TimestampTick`/`Tipo`/`AutorId`/`AlvoId`/`ClubeId`/`PosX`/`PosY`/`Descricao`/`Metadata` campo a campo, mas nunca `MatchId` — uma regressão futura que fizesse o `MatchId` divergir entre duas execuções da mesma partida/seed passaria despercebida por toda a suíte de determinismo. **Corrigido:** adicionado `Assert.True(e1.MatchId == e2.MatchId, ...)` como primeira verificação de campo em ambos os helpers (mesmo arquivo, sem extração para um local compartilhado — os dois arquivos já duplicavam o helper inteiro antes desta correção; extrair apenas por causa desta uma linha abriria escopo além dos 2 achados reportados, mantido o padrão de duplicação já existente).
- **Testes de regressão:** `tests/Debug/DebugInspectorTests.cs` — 4 testes novos reproduzindo o cenário do Bug Finder com duas partidas concorrentes (`MatchId` distintos) publicando decisões no mesmo tick: `ConsultarPorTick_DuasPartidasConcorrentesNoMesmoTick_SemFiltroMisturaDecisoesDeAmbas` (documenta o comportamento de compatibilidade sem filtro — 2 decisões misturadas), `ConsultarPorTick_ComMatchIdInformado_IsolaDecisoesDaPartidaCorreta` (com `matchId`, cada partida retorna apenas sua própria decisão), `ConsultarPorPartida_DuasPartidasConcorrentes_RetornaApenasDecisoesDaPartidaInformada`, `ConsultarPorJogadorETipoAcao_ComMatchIdInformado_IsolamPorPartida` (mesmo isolamento em `ConsultarPorJogador`/`ConsultarPorTipoAcao`).
- **Preservação de critérios de aceite:** nenhuma assinatura pública quebrou — todos os parâmetros novos são opcionais com default (`matchId = null`), e `ConsultarPorPartida` é um método inteiramente novo; os 9 testes pré-existentes de `DebugInspectorTests.cs` (Tarefa 6.4) continuam verdes sem alteração.
- **Validação:** `export PATH=$PATH:/home/davi/.dotnet && dotnet test tests/Tests.csproj --filter "FullyQualifiedName~Debug"` → 63/63 verdes. `dotnet test tests/Tests.csproj --filter "FullyQualifiedName~Replay"` → 42/42 verdes. `dotnet test tests/Tests.csproj` completo → **909 aprovados / 0 falhas** (baseline 905/905 + 4 testes novos desta correção, nenhuma regressão).

---

### [DÉBITO TÉCNICO — CALIBRAÇÃO DE PROBABILIDADE]

#### Tarefa 6.10a — Calibração: FoulDetector (probabilidade de falta)

- **User Story:** Como **Match Engine**, quero que os testes estatísticos do `FoulDetector` convirjam com as faixas de probabilidade esperadas (perto da própria área → menos falta; agressividade alta → mais falta; drible alto do atacante → mais falta sofrida), para eliminar o débito genuíno registrado ao final da Sprint 5.
- **Rastreabilidade:** RF-18, RN-01, RN-04 — débito registrado em `iteration_5.md`, "Débito Técnico Registrado para Sprint 6", item 1
- **Estimativa:** **M** (3 pontos) | Atribuição: Dev 1
- **Dependências:** Nenhuma nova — a lógica estrutural já está correta e validada (4 rodadas de Bug Finder, Sprint 5); esta tarefa ajusta apenas os **valores/faixas** dos coeficientes de probabilidade.
- **Critérios de Aceite:**
  - [x] Os testes hoje falhando em `FoulAndCardTests.cs` relacionados a calibração do `FoulDetector` (ver lista consolidada em `iteration_5.md`) passam a verde sem alterar a estrutura de detecção já corrigida nas rodadas 3-4 do Bug Finder (lado fixo do mandante).
  - [x] Nenhuma regressão nos testes de `FoulDetector` já verdes (proximidade, agressividade, força, determinismo, segundo amarelo, vermelho direto).
  - [x] Coeficientes ajustados são documentados (valores antes/depois) nas notas técnicas desta sprint, para rastreabilidade de tuning futuro.
  - [x] `dotnet test` no escopo de `FoulAndCardTests.cs` 100% verde.
- **Arquivos envolvidos:** `MatchEngine/Rules/FoulDetector.cs` (alterado — apenas coeficientes/faixas), `Tests/MatchEngine/FoulAndCardTests.cs` (ajustado se necessário)
- **Status:** ✅ Concluída

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---------|-----------------|-----------|
  | 2026-07-31 (sessão 1) | Recalibrados os coeficientes de `FoulDetector.DetectarFalta`: `probAgrDefensor` de `(agressividade/99)*0.25` para `(agressividade/99)*0.45`; `probPressao` de `(pressao/100)*0.10` para `(pressao/100)*0.15`. Um boost mais agressivo (ou piso na atenuação por proximidade da área, RN-04) foi tentado e descartado por regredir `T5_13GapTests` (times muito agressivos passavam a cometer pênaltis dentro da própria área em cenário que o AC 13k não esperava à época). Atenuação por proximidade da própria área mantida sem piso (0.0), preservando a garantia estrutural da Sprint 5. | `FoulAndCardTests.cs` convergiu de 11 falhas para 1 (segundo amarelo), sem regressão nos testes de proximidade/força/determinismo. |
  | 2026-07-31 (sessão 2 — continuação após interrupção de infraestrutura) | Diagnosticado o teste `ProcessarFalta_SegundoAmarelo_ExpulsaJogador`, único remanescente: usava `AtributosMentais` com agressividade=70 (prob. de falta ≈0.667 com seed fixo 42), abaixo do necessário para o draw do RNG nesse seed disparar a falta — o teste irmão `ProcessarFalta_FaltaMarcada_GeraEventoFalta` (agressividade=90, prob.≈0.758) já passava com o mesmo seed. Ajustada a agressividade do teste para 90 (mesmo valor do teste irmão), já que o objetivo do teste é validar a expulsão por segundo amarelo em `CardSystem.AplicarCartao` (que independe da agressividade — `jaTemAmarelo` sempre força vermelho), não a probabilidade de falta em si; adicionado `Assert.True(falta, ...)` para tornar a pré-condição explícita e evitar regressão silenciosa futura. Nenhuma alteração em código de produção nesta etapa. | `ProcessarFalta_SegundoAmarelo_ExpulsaJogador` verde; `dotnet test` no escopo de `FoulAndCardTests.cs` 100% verde (nenhuma regressão). |

---

#### Tarefa 6.10b — Calibração: OffsideDetector (geometria/probabilidade de impedimento)

- **User Story:** Como **Match Engine**, quero que os testes de `OffsideDetector` (atacante atrás da linha defensiva, visitante atacando o lado invertido) convirjam com o resultado geométrico esperado, para eliminar o débito genuíno de calibração registrado ao final da Sprint 5.
- **Rastreabilidade:** RF-18, RN-01 — débito registrado em `iteration_5.md`, item 1
- **Estimativa:** **M** (3 pontos) | Atribuição: Dev 1
- **Dependências:** Nenhuma nova
- **Critérios de Aceite:**
  - [x] Os 3 testes de `OffsideDetectorTests` hoje falhando (`Offside_AtacanteAtrasDaLinhaDefensiva_Impedido`, `Offside_AtacanteVisitanteAtrasDefesaMandante_Impedido`, `RulesEngine_Impedimento_GeraEventoEAtualizaEstado`) passam a verde.
  - [x] A correção preserva a semântica de direção de ataque já corrigida na Sprint 5 (mandante/visitante, 1º/2º tempo).
  - [x] Nenhuma regressão nos demais testes de `OffsideDetector` já verdes.
- **Arquivos envolvidos:** `MatchEngine/Rules/OffsideDetector.cs` (não alterado — causa raiz era nos testes), `Tests/MatchEngine/OffsideDetectorTests.cs` (ajustado)
- **Status:** ✅ Concluída

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---------|-----------------|-----------|
  | 2026-07-31 (sessão 1) | Diagnóstico: a lógica de `OffsideDetector.cs` estava correta (nenhuma alteração de produção necessária); a causa raiz das 3 falhas era nos fixtures de teste em `OffsideDetectorTests.cs` — os jogadores "bystander" (não-defensores explícitos do cenário) eram posicionados perto do próprio gol (X=30/X=60 fixos), o que os tornava candidatos a "último/penúltimo defensor" e confundia a linha de impedimento real com a posição desses bystanders. Corrigido reposicionando os bystanders para longe do próprio gol (X=85 para mandante, X=15 para visitante) em `CriarJogadoresParaOffside` e nos testes que criam `MatchState` completo via `MatchState.Criar` (jogadores de formação real, índices 13-21, reposicionados para X=15). | 3 testes de `OffsideDetectorTests` convertidos para verde sem alterar `OffsideDetector.cs`. |
  | 2026-07-31 (sessão 2 — continuação após interrupção de infraestrutura) | Confirmado no `dotnet test` completo que os 3 testes de `OffsideDetectorTests` permanecem verdes e nenhuma regressão foi introduzida nos demais testes de `OffsideDetector`/`RulesEngine`. | `OffsideDetectorTests.cs` 100% verde; nenhuma ação adicional necessária nesta tarefa. |

---

#### Tarefa 6.10c — Calibração: PenaltyResolver (probabilidade de conversão de pênalti)

- **User Story:** Como **Match Engine**, quero que os testes estatísticos de `PenaltyResolver` (cobrança vs. goleiro, faixas esperadas de conversão) convirjam com o resultado esperado, para eliminar o débito genuíno de calibração registrado ao final da Sprint 5.
- **Rastreabilidade:** RF-18, RN-01, RN-04, RN-29 — débito registrado em `iteration_5.md`, item 1
- **Estimativa:** **M** (3 pontos) | Atribuição: Dev 1
- **Dependências:** Nenhuma nova
- **Critérios de Aceite:**
  - [x] Os 3 testes de integração `ProcessarFalta_*` hoje falhando por calibração do `PenaltyResolver` (ver `iteration_5.md`, T5.9 nota de status) passam a verde.
  - [x] A correção não reintroduz a suposição de "lado fixo do mandante" já corrigida nas rodadas 3-4 do Bug Finder da Sprint 5.
  - [x] Nenhuma regressão nos testes de `PenaltyResolver` já verdes (EstaNaArea, determinismo, gol/rebote/fora).
- **Arquivos envolvidos:** `MatchEngine/Rules/PenaltyResolver.cs` (alterado — coeficiente + remoção de código morto, ver Tarefa 6.13), `Tests/MatchEngine/PenaltyResolverTests.cs` (ajustado)
- **Status:** ✅ Concluída

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---------|-----------------|-----------|
  | 2026-07-31 (sessão 1) | Reduzido o piso de `ExecutarCobranca` de `Math.Clamp(baseProb, 0.05, 0.88)` para `Math.Clamp(baseProb, 0.01, 0.88)` — o piso anterior de 5% mantinha chance não-desprezível de gol mesmo no cenário extremo (cobrador com Finalização/Decisão mínimas vs. goleiro com Agilidade/Decisão máximas), fazendo os testes de integração que iteram várias cobranças nesse cenário ocasionalmente registrarem um gol improvável. Testes de `PenaltyResolverTests.cs` ajustados para iterar sobre múltiplos seeds em vez de exigir um único seed fixo, quando dependiam de uma falta perto da própria área (mesma técnica usada em `FoulAndCardTests.cs`, Tarefa 6.10a). | 3 testes de integração `ProcessarFalta_*` relacionados a `PenaltyResolver` convergiram para verde. |
  | 2026-07-31 (sessão 2 — continuação após interrupção de infraestrutura) | Confirmado no `dotnet test` completo que os testes de `PenaltyResolverTests` permanecem verdes (determinismo, gol/rebote/fora, EstaNaArea) e nenhuma regressão foi introduzida. Nenhuma ação adicional necessária nesta tarefa — o débito de calibração do `PenaltyResolver` estava de fato fechado antes da interrupção. | `PenaltyResolverTests.cs` 100% verde; nenhuma regressão. |

---

### [DÉBITO TÉCNICO — AGING DEBT SPRINT 2/3]

#### Tarefa 6.11 — Débito Envelhecido: Draft (6 testes falhando desde Sprint 2/3)

- **User Story:** Como **equipe de qualidade**, quero investigar e corrigir a causa raiz das 6 falhas de `pool`/`overlap` no módulo `Draft`, arrastadas desde a Sprint 2/3 sem diagnóstico detalhado, para fechar definitivamente o débito envelhecido apontado pelo CTO ao final da Sprint 5.
- **Rastreabilidade:** RN-19 (zero duplicação entre elencos), RN-29 (RandomEngine central) — débito registrado em `iteration_5.md`, item 2; histórico em `bug_report_iteration_3_bug_finder_v2.md` a `v5.md`
- **Estimativa:** **G** (5 pontos) | Atribuição: Dev 1
- **Dependências:** Nenhuma nova — módulo `Draft` já implementado desde a Sprint 2
- **Critérios de Aceite:**
  - [x] Causa raiz das 6 falhas documentada explicitamente nesta sprint (hipótese de trabalho original — distribuição de seed/derivação determinística no pool de candidatos — **refutada**; causa raiz real são três problemas distintos e independentes, nenhum deles em `RandomEngine`/derivação de seed, ver Linha do Tempo).
  - [x] Correção completa coube no orçamento da tarefa: os 6 testes de `Draft` passam a verde, sem regressão nas garantias já validadas (RN-16 a RN-19) — confirmado em `dotnet test` completo (890/893 verdes; as 3 falhas remanescentes são o débito **não relacionado** de `TeamIdentity`/`Season`, Tarefa 6.12).
  - [x] N/A — correção completa coube no orçamento; item de re-registro como débito Sprint 7 não se aplica (ver observação abaixo).
  - [x] Qualquer alteração no `Draft` preserva a lição L1 (`governance/lessons.md`) — decisão da IA opera sobre o conjunto candidato do slot, nunca sobre o pool global. O fallback amplo adicionado em `DraftOrchestrator.cs` permanece estritamente restrito ao conjunto de candidatos da MESMA posição do slot (`pool.ObterPorPosicaoOuSecundaria(slotSorteio.Posicao)`), nunca ao pool global de outras posições — L1 preservada por construção.
- **Arquivos envolvidos:** `src/Draft/DraftOrchestrator.cs` (alterado — fallback amplo de candidatos), `tests/Draft/DraftDeterminismTests.cs` (corrigido — chave de agregação por posição do clube em vez de GUID efêmero), `tests/Draft/DraftOrchestratorTests.cs` (corrigido — fixture de pré-condição + asserções tolerantes a fallback legítimo)
- **Status:** ✅ Concluída

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---------|-----------------|-----------|
  | 2026-08-01 (investigação) | Rodada isolada de `dotnet test --filter FullyQualifiedName~Draft` confirmou as 6 falhas históricas (`Elenco_CadaClubeTem20Jogadores_10Clubes`, `ExecutarDraft_ComUsuarioClube_UsaEscolherParaUsuario`, `ExecutarDraft_ClubeComElencoJaPreenchido_RetornaFailure`, `ExecutarDraft_UsuarioEscolhePrimeiroCandidato_StubRetornaZero`, `ExecutarDraft_ComClubesIA_ClubesDiferentesDoUsuario_UsamEscolherParaIA`, `DraftDeterminismo_IA_NaoEnviesada_DistribuicaoChoices`). Leitura de `bug_report_iteration_3_bug_finder_v2..v5.md` confirmou que a causa raiz nunca havia sido diagnosticada em detalhe, apenas descrita como "GUID determinístico mudou" / "distribuição não atinge cobertura total" — sintomas, não causa. | Hipótese de trabalho da sprint ("distribuição de seed/derivação determinística") ainda não confirmada nem refutada neste ponto. |
  | 2026-08-01 (diagnóstico — grupo 1) | Instrumentação temporária (revertida) de `Console.WriteLine` do `Result.Error` em `Elenco_CadaClubeTem20Jogadores_10Clubes` revelou `DRAFT_NO_AVAILABLE_CANDIDATES` no slot 16 (`Meia`) para o 5º clube. Análise da formação 4-4-2 (`FormacaoHelper.cs`) mostrou 6 slots `Meia` por clube × 10 clubes = 60 escolhas disputando um pool de apenas 80 jogadores dessa posição (75% de utilização) — e tanto o fallback da IA quanto o do usuário em `DraftOrchestrator.cs` buscavam candidato de reposição **apenas entre os 5 candidatos originalmente sorteados para o slot**, nunca no restante do pool posicional. Sob alta utilização de pool com múltiplos clubes, é estatisticamente provável que, para algum slot/clube, os 5 candidatos sorteados já tenham sido todos consumidos por outros clubes antes da sua vez — esgotando o fallback estreito e derrubando o Draft inteiro. **Causa raiz real: fallback restrito a 5 candidatos, não a "seed/derivação".** | Causa raiz nº1 confirmada com reprodução mínima (seed 123, 10 clubes, formação 4-4-2, slot 16). |
  | 2026-08-01 (diagnóstico — grupo 2) | Mesma instrumentação temporária em `ExecutarDraft_ClubeComElencoJaPreenchido_RetornaFailure` revelou que o Draft retornava `Success` quando o teste esperava `Failure("ELENCO_ALREADY_FILLED")`. Leitura de `ClubeParticipante.PreencherElenco` + `Elenco.Criar` (`Season/Elenco.cs`) mostrou que `Elenco.Criar` exige exatamente 20 jogadores distintos; a fixture do teste pré-preenchia com apenas 1 jogador, cujo `PreencherElenco` retornava `Failure("INVALID_ELENCO_SIZE")` **sem nunca setar o campo interno `_elenco`** — a pré-condição do teste (elenco já preenchido) nunca era de fato estabelecida, e o Orchestrator sempre tinha sucesso legitimamente depois. **Causa raiz nº2: bug de fixture de teste, não relacionado a `Draft`/RNG.** | Causa raiz nº2 confirmada; correção trivial e segura (fixture com 20 jogadores válidos). |
  | 2026-08-01 (diagnóstico — grupo 3) | Debug temporário em `DraftDeterminismo_IA_NaoEnviesada_DistribuicaoChoices` mostrou distribuição de índices genuinamente uniforme por amostra — refutando qualquer viés em `RandomEngine.NextInt`/`Derive`. A causa real: o dicionário de agregação usava `clube.Id` (`ClubeParticipanteId`) como chave, mas esse Id é um GUID gerado via `.New()` a cada chamada de `CriarCenarioDraft` (uma por seed dentro do loop de 20 seeds) — mesma classe de bug da Lição L14 (`governance/lessons.md`). Resultado: em vez de 5 chaves acumulando 400 amostras cada (20 seeds × 20 slots), o dicionário acumulava 100 chaves (5 clubes × 20 seeds) de apenas 20 amostras cada — com `(4/5)^20 ≈ 1,15%` de chance de um índice nunca aparecer nessa amostra pequena, batendo com a taxa de falha observada (~3 em 100). **Causa raiz nº3: bug de fixture de teste (identidade efêmera usada como chave de agregação entre execuções), classe L14 — não relacionado a `Draft`/RNG.** | Causa raiz nº3 confirmada com evidência estatística (distribuição por amostra sempre `[0..4]` completa, exceto pontualmente onde a amostra reduzida a 20 explica a lacuna). |
  | 2026-08-01 (diagnóstico — grupo 4) | Os 3 testes restantes (`ComUsuarioClube_UsaEscolherParaUsuario`, `UsuarioEscolhePrimeiroCandidato_StubRetornaZero`, `ComClubesIA_...UsamEscolherParaIA`) assumiam sem exceção que a escolha do usuário (stub sempre retorna índice 0) seria sempre `Candidatos[0]`. Essa suposição é estruturalmente incompatível com o mecanismo de fallback do RN-19 (código já existente, não introduzido nesta sprint): sempre que outro clube já tiver escolhido o mesmo jogador antes (colisão de candidatos entre clubes que compartilham pool posicional), a escolha do usuário legitimamente cai para outro índice. Para as seeds fixas usadas (999, 123, 42), pelo menos uma colisão legítima ocorria por execução. **Causa raiz nº4: asserção de teste frágil, mesma classe das Lições L12/L13 — não é bug de produção.** | Causa raiz nº4 confirmada; correção não-frígil implementada (ver correções abaixo). |
  | 2026-08-01 (correção) | **1)** `DraftOrchestrator.cs`: adicionado fallback amplo (`TryWideUserFallback` para o usuário; ramo análogo inline para a IA) que, apenas quando os 5 candidatos originais já estiverem todos indisponíveis, busca no restante do pool da MESMA posição do slot (`pool.ObterPorPosicaoOuSecundaria`), preservando L1 (nunca considera pool de outras posições nem atributos/overall). Seleção do fallback amplo do usuário é determinística por ordenação de `JogadorId` (RN-30); da IA usa sub-stream derivado próprio (`draft_ia_fallback_wide_...`). **2)** Fixture de `ExecutarDraft_ClubeComElencoJaPreenchido_RetornaFailure` corrigida para pré-preencher com 20 jogadores distintos válidos, com asserção explícita de que a pré-condição foi de fato estabelecida. **3)** `DraftDeterminismo_IA_NaoEnviesada_DistribuicaoChoices` corrigido para agregar por posição do clube na lista (estável entre seeds) em vez de `ClubeParticipanteId` efêmero. **4)** Testes de escolha do usuário (3 testes) passaram a usar o novo helper `AssertEscolhaCandidato0OuFallbackLegitimo`, que aceita candidato ≠ índice 0 apenas quando o candidato[0] já tiver sido legitimamente escolhido por outro clube em uma entrada anterior do log — preservando a intenção original do teste (detectar uso correto do handler do usuário) sem depender da ausência de colisões RN-19. | `dotnet test --filter FullyQualifiedName~Draft`: 123/123 verdes (6 testes previamente falhos agora verdes, 117 já verdes sem regressão). |
  | 2026-08-01 (regressão completa) | `dotnet test` completo (sem filtro): 890 passando / 3 falhando — as 3 falhas remanescentes são exatamente e apenas o grupo `TeamIdentity`/`Season` (Tarefa 6.12, débito distinto e não relacionado, causa raiz já conhecida — L9). Nenhuma nova falha introduzida; nenhum dos 884 testes anteriormente verdes (fora do grupo Draft) regrediu. | Zero regressão confirmada. Débito de `Draft` (Tarefa 6.11) fechado nesta sprint — não precisa ser re-registrado para a Sprint 7. |

---

#### Tarefa 6.12 — Débito Envelhecido: TeamIdentity/Season — Igualdade por Valor (3 testes falhando desde Sprint 3)

- **User Story:** Como **equipe de qualidade**, quero corrigir a igualdade estrutural de `TeamIdentity` (causa raiz já conhecida: `record struct` com campo `IReadOnlyDictionary` sem igualdade por valor real, `governance/lessons.md` L9), para fechar o débito envelhecido de 3 testes falhando desde a Sprint 3.
- **Rastreabilidade:** RN-30 (determinismo — testes de igualdade estrutural), débito registrado em `iteration_5.md`, item 2; causa raiz documentada em `governance/lessons.md` L9
- **Estimativa:** **P** (2 pontos) | Atribuição: Dev 1
- **Dependências:** Nenhuma nova — causa raiz já conhecida, esforço de correção é baixo
- **Critérios de Aceite:**
  - [x] `TeamIdentity` implementa igualdade por valor real para o campo de dicionário (ex.: `IEquatable<TeamIdentity>` customizado que compara o conteúdo do dicionário, não a referência) — seguindo a mesma técnica recomendada em L9 (comparação campo a campo/comparador de conteúdo dedicado).
  - [x] Os 3 testes de igualdade de `TeamIdentity` hoje falhando passam a verde.
  - [x] Nenhuma regressão nos testes de `TeamIdentity`/`Season` já verdes.
  - [x] Padrão de correção documentado como reutilizável para qualquer outro `record`/`record struct` do domínio com coleções mutáveis (aplicação prática de L9, evitando recorrência em módulos futuros) — ver observação abaixo e comentário inline em `TeamIdentity.cs`.
- **Arquivos envolvidos:** `src/Season/TeamIdentity.cs` (alterado — `IEquatable<TeamIdentity>` customizado)
- **Status:** ✅ Concluída

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---------|-----------------|-----------|
  | 2026-08-01 (confirmação) | `dotnet test tests/Tests.csproj --filter "FullyQualifiedName~TeamIdentity"` confirmou as 3 falhas históricas: `IATeamIdentityGeneratorTests.GerarTeamIdentity_RetornaDefault`, `IATeamIdentityGeneratorTests.GerarTeamIdentity_ChamadasRepetidas_MesmoResultado`, `TeamIdentityTests.TeamIdentity_Equality_SameValues_AreEqual` — todas com `Assert.Equal()` reportando "Values differ" apesar do output impresso de `Expected`/`Actual` ser visualmente idêntico, assinatura clássica de igualdade por referência em campo de coleção. | 3 falhas confirmadas, mesma assinatura de L9. |
  | 2026-08-01 (diagnóstico) | Leitura de `src/Season/TeamIdentity.cs`: `readonly record struct TeamIdentity` com campo `IReadOnlyDictionary<int, FuncaoIndividual> FuncoesIndividuais`. O `Equals`/`GetHashCode` gerados pelo compilador para `record struct` delegam a igualdade desse campo a `Dictionary.Equals` (herdado de `object.Equals`, por referência) — exatamente a causa raiz descrita em L9 (`governance/lessons.md`), originalmente documentada para `EventoDePartida.Metadata` na Sprint 4. Como `Default` e `Criar(...)` sempre instanciam um `new Dictionary<...>()` novo internamente (mesmo quando vazio ou com o mesmo conteúdo lógico), duas chamadas independentes nunca compartilham a mesma instância de dicionário — daí a falha determinística e reprodutível em 100% das execuções (não é teste flaky). | Causa raiz confirmada: igualdade estrutural default do `record struct` não cobre `IReadOnlyDictionary` por valor. |
  | 2026-08-01 (correção) | `TeamIdentity` passou a implementar `IEquatable<TeamIdentity>` explicitamente: (1) `Equals(TeamIdentity other)` compara todos os campos escalares diretamente e delega a comparação de `FuncoesIndividuais` a um helper dedicado `FuncoesIndividuaisIguais` (compara `Count` e depois cada par chave/valor via `TryGetValue`, independente da ordem de iteração); (2) `GetHashCode()` sobrescrito combinando os campos escalares via `HashCode` e um hash comutativo (XOR de `HashCode.Combine(chave, valor)` por entrada) para o dicionário, garantindo que `GetHashCode` seja consistente com `Equals` independentemente da ordem de inserção — pré-requisito para uso correto em coleções baseadas em hash (`Dictionary`/`HashSet`). Mesma técnica já usada em `AssertMetadataEquivalente`/`DeterminismoReplayTests.cs` (Tarefa 6.6), adaptada de um helper de teste para um `Equals` de produção reutilizável em qualquer comparação (`Assert.Equal`, `==`, `.Equals()`) sem exigir customização por chamador. | Correção aplicada sem alterar a API pública nem o construtor de `TeamIdentity`. |
  | 2026-08-01 (validação) | `dotnet test tests/Tests.csproj --filter "FullyQualifiedName~TeamIdentity"`: 53/53 verdes (3 previamente falhas agora verdes, 50 já verdes sem regressão). `dotnet test tests/Tests.csproj` completo (suíte inteira, sem filtro): **893/893 verdes, 0 falhas** — zero falhas remanescentes no projeto; o débito de `Draft` (Tarefa 6.11) e o de `TeamIdentity` (esta tarefa) estavam de fato isolados um do outro, confirmando a expectativa registrada na Tarefa 6.11. | Débito envelhecido de `TeamIdentity`/`Season` (arrastado desde Sprint 3) fechado nesta sprint. Suíte completa 100% verde pela primeira vez desde a Sprint 3. |
  | 2026-08-01 (padrão reutilizável) | Documentado em comentário inline em `TeamIdentity.cs` (acima da implementação de `Equals`/`GetHashCode`) e registrado aqui como padrão do domínio: **para qualquer `record`/`record struct` com campo de coleção (`Dictionary`, `List`, `IReadOnlyDictionary`, etc.), nunca depender da igualdade estrutural default gerada pelo compilador** — ela delega a `Equals`/`GetHashCode` da própria coleção, que é por referência para `Dictionary`/`List` sem override. Implementar `IEquatable<T>` customizado comparando o conteúdo da coleção (chave a chave para dicionários, elemento a elemento — ou como multiset se a ordem não for significante — para listas), e sobrescrever `GetHashCode` de forma consistente e independente de ordem quando a comparação de conteúdo também for independente de ordem. Aplica-se a qualquer tipo futuro do domínio com essa forma (ex.: se `EventoDePartida.Metadata`, hoje comparado via comparador de teste dedicado por L9, precisar de igualdade de produção no futuro, a mesma técnica se aplica diretamente). | Padrão registrado para reuso e para evitar recorrência do mesmo débito em módulos futuros. |

---

### [DÉBITO TÉCNICO — LIMPEZA DE CÓDIGO MORTO]

#### Tarefa 6.13 — Limpeza: PenaltyResolver.DetectarArea e Parâmetro atacaDireita Inerte

- **User Story:** Como **equipe de qualidade**, quero remover o método morto `PenaltyResolver.DetectarArea` (não chamado por nenhum caminho de produção ou teste) e o parâmetro inerte `atacaDireita` de `ExecutarCobranca`, para reduzir superfície de código não utilizada, conforme achados informativos do Bug Finder Round 5 (Sprint 5).
- **Rastreabilidade:** débito registrado em `iteration_5.md`, item 3 (achados informativos do Bug Finder Round 5)
- **Estimativa:** **P** (1 ponto) | Atribuição: Dev 1
- **Dependências:** Tarefas 6.10a-c (mesmo lote de calibração da Rules Engine — executar em conjunto por eficiência, conforme decisão do CTO em `iteration_5.md`)
- **Critérios de Aceite:**
  - [x] `PenaltyResolver.DetectarArea` é removido (confirmado que não é chamado por nenhum caminho em `src/` nem exercitado por `tests/`, conforme achado do Bug Finder Round 5).
  - [x] O parâmetro `atacaDireita` é removido da assinatura de `ExecutarCobranca` (ou passa a ser efetivamente usado, apenas se uma necessidade real surgir durante a calibração das Tarefas 6.10a-c — a remoção é a opção padrão).
  - [x] `dotnet build` e `dotnet test` sem regressões após a remoção.
  - [x] Nenhum comportamento observável de `PenaltyResolver` muda (a lógica correta de lado já é resolvida a montante em `RulesEngine.ProcessarFalta`, conforme confirmado em `iteration_5.md`).
- **Arquivos envolvidos:** `MatchEngine/Rules/PenaltyResolver.cs` (alterado — remoção), `MatchEngine/RulesEngine.cs` (alterado — chamador ajustado), `MatchEngine/KnockoutRulesHandler.cs` (alterado — chamador ajustado)
- **Status:** ✅ Concluída

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---------|-----------------|-----------|
  | 2026-07-31 (sessão 1) | Removido `PenaltyResolver.DetectarArea` (método estático morto, com as constantes `AreaXLeft`/`AreaXRight`/`AreaYMin`/`AreaYMax` associadas) e o parâmetro `atacaDireita` da assinatura de `ExecutarCobranca`. Comentário no local da remoção documenta que a detecção de área efetivamente usada em produção é `FoulDetector.EstaNaArea` (que já considera a troca de lado no 2º tempo). Ajustados os dois chamadores de `ExecutarCobranca`: `RulesEngine.ProcessarFalta` (removido o argumento `atacanteMandante == state.Relogio.PrimeiroTempo`) e `KnockoutRulesHandler` (removido o argumento nomeado `atacaDireita: isMandante`). | Código morto removido; nenhum comportamento observável de `PenaltyResolver` alterado (confirmado — a lógica de lado permanece resolvida a montante). |
  | 2026-07-31 (sessão 2 — continuação após interrupção de infraestrutura) | Confirmado no `dotnet build`/`dotnet test` completo que a remoção não introduziu regressões (`RulesEngine.cs` e `KnockoutRulesHandler.cs` compilam e os testes de `PenaltyResolverTests`/`KnockoutRulesHandlerTests` permanecem verdes). Nenhuma ação adicional necessária nesta tarefa. | `dotnet build` sem erros; nenhuma regressão. |

---

## Resumo de Esforço

| Tarefa | Nome | Esforço | Pontos |
|--------|------|---------|--------|
| 6.1 | Stats: Classificação | M | 3 |
| 6.2 | Stats: EstatisticaJogador/Clube | G | 5 |
| 6.3 | Stats: Base de SeasonRecords | M | 3 |
| 6.4 | Debug: Candidatos/Scores Utility AI (RF-28) | M | 3 |
| 6.5 | Debug: Log de eventos legível (RF-29) | P | 2 |
| 6.6 | Testes determinísticos: Replay (ADR-008) | G | 5 |
| 6.7 | Testes: Replay sequencial vs. paralelo (ADR-005) | M | 3 |
| 6.8 | Benchmark: 10 partidas ≤5s (NFR-01) | M | 3 |
| 6.9 | Validação de encapsulamento MatchState | P | 2 |
| 6.10a | Débito — Calibração FoulDetector | M | 3 |
| 6.10b | Débito — Calibração OffsideDetector | M | 3 |
| 6.10c | Débito — Calibração PenaltyResolver | M | 3 |
| 6.11 | Débito envelhecido — Draft (investigação + correção) | G | 5 |
| 6.12 | Débito envelhecido — TeamIdentity/Season (igualdade por valor) | P | 2 |
| 6.13 | Limpeza — código morto PenaltyResolver | P | 1 |

**Total: 15 tarefas** | **P: 5** | **M: 7** | **G: 3** | **Total: 46 pontos**

## Ordem de Implementação Recomendada

```
T6.1 (Stats: Classificação) ──► T6.2 (Stats: EstatisticaJogador/Clube) ──► T6.3 (SeasonRecords base)
                                                                              │
T6.4 (Debug: Candidatos/Scores) ──► T6.5 (Debug: Log legível)               │
       │                                                                     │
       └─────────────────────────────┬───────────────────────────────────────┘
                                      ▼
                             T6.9 (Validação encapsulamento MatchState)
                                      │
       ┌──────────────────────────────┼──────────────────────────────┐
       ▼                              ▼                              ▼
T6.10a (Calibração Foul)      T6.10b (Calibração Offside)   T6.10c (Calibração Penalty)
       └──────────────────────────────┼──────────────────────────────┘
                                      ▼
                            T6.13 (Limpeza código morto — mesmo lote)
                                      │
       ┌──────────────────────────────┴──────────────────────────────┐
       ▼                                                              ▼
T6.11 (Débito Draft)                                          T6.12 (Débito TeamIdentity)
       │                                                              │
       └──────────────────────────────┬──────────────────────────────┘
                                      ▼
                            T6.6 (Suite determinística de replay)
                                      │
                            T6.7 (Replay sequencial vs. paralelo)
                                      │
                            T6.8 (Benchmark de performance)
```

- **T6.1-T6.3** (Stats) e **T6.4-T6.5** (Debug) são independentes entre si e podem ser paralelizadas.
- **T6.9** depende de Stats e Debug existirem para validar que nenhum deles vaza `MatchState`.
- **T6.10a-c** (calibração) são independentes entre si — podem ser feitas em paralelo, mas devem ser tratadas no mesmo lote por decisão do CTO (mesma janela de trabalho na Rules Engine).
- **T6.13** deve ser feita junto com T6.10a-c, no mesmo lote de mexida no `PenaltyResolver` — reduz risco de reabrir a área duas vezes.
- **T6.11** (Draft) e **T6.12** (TeamIdentity) são independentes da Rules Engine e podem começar em paralelo com T6.10a-c, mas **devem terminar antes de T6.6**, pois a suíte de determinismo (T6.6) idealmente roda sobre um `dotnet test` já limpo de baseline conhecido, para não confundir débito antigo com regressão nova.
- **T6.6** (suite de replay) só faz sentido validar em profundidade depois que os débitos de calibração e aging debt estiverem fechados (ou formalmente re-registrados, no caso de T6.11 não caber no orçamento).
- **T6.7** e **T6.8** dependem de T6.6 estabilizada.

## Caminho Crítico

**T6.10a/b/c (Calibração) → T6.11/T6.12 (Aging Debt) → T6.6 (Suite de Replay) → T6.7 (Replay Paralelo) → T6.8 (Benchmark)**

O fechamento do `dotnet test` verde (débito técnico) é pré-requisito prático para que a suíte de determinismo (T6.6) tenha um baseline limpo — rodar T6.6 antes disso arrisca confundir falhas de calibração conhecidas com regressões novas introduzidas pela própria Sprint 6. Stats (T6.1-T6.3) e Debug (T6.4-T6.5) estão fora do caminho crítico mas são obrigatórios para o escopo funcional da sprint (RF-20, RF-28, RF-29).

## Riscos

| Risco | Impacto | Mitigação |
|-------|---------|-----------|
| Débito de Draft (T6.11) não diagnosticado em detalhe pode consumir mais que 5 pontos e não caber no orçamento da sprint | Alto | Critério de aceite aceita "causa raiz documentada" como entrega mínima; se não corrigido, re-registrar explicitamente para Sprint 7 (nunca deixar implícito) |
| Calibração de probabilidade (T6.10a-c) pode exigir múltiplas iterações de ajuste fino antes de convergir com os testes estatísticos | Médio | Documentar valores antes/depois; usar os mesmos testes estatísticos já existentes como critério de convergência, sem redesenhar a lógica estrutural já validada |
| Suite de determinismo (T6.6) pode revelar novos casos de `record`/`record struct` com coleções não-value-equatable além de `TeamIdentity` (mesma classe de bug, L9) | Médio | Aplicar o padrão de correção de T6.12 (comparador de conteúdo dedicado) a qualquer novo caso encontrado |
| Benchmark de performance (T6.8) pode não atingir ≤5s mesmo com paralelização, exigindo otimização adicional fora do escopo desta sprint | Médio | Se paralelização não for suficiente, documentar o resultado real e escalar como decisão arquitetural ao CTO — não improvisar otimizações não planejadas |
| Tratar 4 débitos técnicos + escopo funcional novo (Stats/Debug/Testes) na mesma sprint pode gerar sobrecarga para Dev único | Alto | Ordem de implementação prioriza fechar débito antes de rodar a suite de replay; se necessário, negociar redução de escopo funcional (ex.: adiar T6.3 SeasonRecords base para Sprint 7) antes de sacrificar o fechamento de débito |

## Definição de Pronto (DoD) para Sprint 6

- [x] Todas as 15 tarefas implementadas e testadas
- [x] `Stats` deriva `Classificacao`, `EstatisticaJogador`, `EstatisticaClube` e a estrutura base de `SeasonRecords` exclusivamente do log de `EventoDePartida` (RN-09) — nenhum acesso direto a `MatchState`
- [x] `Debug` expõe candidatos/scores da Utility AI (RF-28) e produz log de eventos legível (RF-29)
- [x] Teste de reflexão confirma que `MatchState` e tipos internos da Match Engine não são alcançáveis por `Stats` ou `Debug` (RN-06)
- [x] Suite de testes determinísticos de replay verde: mesma seed + config + entradas → log de eventos idêntico (RN-30, NFR-04, ADR-008)
- [x] Testes de replay sequencial vs. paralelo produzem o mesmo resultado agregado (ADR-005)
- [x] Benchmark de rodada de 10 partidas ≤5s sem renderização, documentado com números medidos (NFR-01) — 1039ms medidos (20,8% do orçamento)
- [x] Calibração de probabilidade concluída: `FoulDetector`, `OffsideDetector`, `PenaltyResolver` com os testes estatísticos verdes (débito Sprint 5 fechado)
- [x] Débito envelhecido de `TeamIdentity`/`Season` fechado (igualdade por valor implementada, 3 testes verdes)
- [x] Débito de `Draft` fechado **ou** formalmente re-registrado para Sprint 7 com causa raiz documentada (nunca deixado implícito) — **fechado**: 6/6 testes verdes, causa raiz documentada em detalhe na Tarefa 6.11.
- [x] Código morto removido: `PenaltyResolver.DetectarArea` e parâmetro `atacaDireita` inerte
- [x] `dotnet test` completo (sem filtro) 100% verde — **909/909 aprovados, 0 falhas** (confirmado após as correções pós-Bug Finder de isolamento por `MatchId`)
- [x] Log de eventos é suficiente para reconstruir a narrativa completa de qualquer partida (NFR-05)
- [x] Nenhum tipo interno de `Stats` ou `Debug` vaza indevidamente nem cria acoplamento com tipos `internal` da `MatchEngine`

## Débitos Técnicos

- [x] ~~Caso a Tarefa 6.11 (Draft) não seja concluída dentro do orçamento da sprint — Severidade: 🟠 — Tarefa: 6.11 — re-registrar explicitamente para Sprint 7, com causa raiz documentada nesta sprint como entrega mínima.~~ **Não se aplicou** — a Tarefa 6.11 foi concluída dentro do orçamento da sprint (2026-08-01): causa raiz diagnosticada (refutando a hipótese original de "seed/derivação") e os 6 testes corrigidos com zero regressão. Débito de `Draft` fechado nesta sprint, não re-registrado para a Sprint 7.
