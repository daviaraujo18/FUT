# Iteration 6 — Match Engine Integração: Stats + Debug + Testes Determinísticos + Débito Técnico

> Status: 📋 Planejada | Período: 2 semanas | Dependências: Sprint 5 (Match Engine completo: Utility AI, Probability Engine, Rules Engine, KnockoutRules, Fatigue), Sprint 2 (Season para seed)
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
  - [ ] Teste roda uma rodada de N partidas (seeds independentes por partida via derivação de sub-stream, `governance/lessons.md` L2) sequencialmente e depois em paralelo, comparando os `MatchResult` agregados.
  - [ ] Confirma que cada partida deriva seu `matchSeed` de forma independente da ordem de execução (pré-condição já estabelecida na Sprint 2, L2 — apenas validada aqui no contexto de paralelismo real).
  - [ ] Testes: 10 partidas sequenciais vs. 10 em paralelo → mesmos resultados; nenhuma partida compartilha estado mutável entre execuções paralelas (sem race condition).
- **Arquivos envolvidos:** `Tests/MatchEngine/ReplayParaleloTests.cs` (novo)
- **Status:** ⬜ Pendente

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---------|-----------------|-----------|
  |         |                 |           |

---

#### Tarefa 6.8 — Benchmark de Performance: Rodada de 10 Partidas ≤5s (NFR-01)

- **User Story:** Como **equipe de qualidade**, quero medir o tempo de execução de uma rodada de 10 partidas completas sem renderização, para confirmar que a Match Engine atende ao orçamento de performance definido (NFR-01: ≤5s) antes de avançar para as sprints de Competition System e Full Season Loop.
- **Rastreabilidade:** NFR-01
- **Estimativa:** **M** (3 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefa 6.7 (execução paralela validada, caso necessário para atingir o orçamento)
- **Critérios de Aceite:**
  - [ ] Benchmark automatizado (`BenchmarkDotNet` ou medição simples via `Stopwatch` em teste de integração) mede o tempo de 10 partidas completas (90min + eventuais prorrogação/pênaltis) sem qualquer renderização.
  - [ ] Se o benchmark sequencial não atingir ≤5s, ativar paralelização via `Task.WhenAll` (ADR-005, já prevista como opcional) e reavaliar.
  - [ ] Resultado do benchmark documentado no `iteration_6.md` (seção de notas técnicas) com os números medidos, ambiente e decisão tomada (sequencial suficiente vs. paralelização ativada).
  - [ ] Testes: benchmark roda de forma determinística (mesmas seeds) para permitir comparação entre execuções futuras.
- **Arquivos envolvidos:** `Tests/MatchEngine/PerformanceBenchmarkTests.cs` (novo), possível `MatchEngine/MatchRunner.cs` (novo, se paralelização for ativada)
- **Status:** ⬜ Pendente

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---------|-----------------|-----------|
  |         |                 |           |

---

#### Tarefa 6.9 — Validação de Encapsulamento: MatchState Não Vaza Fora do Módulo (RN-06)

- **User Story:** Como **arquiteto**, quero um teste de reflexão que confirme que `MatchState` e demais tipos internos da Match Engine nunca são alcançáveis fora do módulo `MatchEngine` — nem diretamente, nem através dos novos módulos `Stats` e `Debug` introduzidos nesta sprint — para preservar a garantia estrutural já validada na Sprint 4 (Tarefa 8g).
- **Rastreabilidade:** RN-06
- **Estimativa:** **P** (2 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefas 6.1 e 6.4 (módulos Stats e Debug já criados)
- **Critérios de Aceite:**
  - [ ] Teste de reflexão (extensão do já existente na Sprint 4) varre os assemblies `Stats` e `Debug` e confirma que nenhum tipo público desses módulos expõe ou referencia `MatchState`, `PlayerState`, `BallState` ou qualquer tipo `internal` do `MatchEngine`.
  - [ ] Confirma que `Stats` e `Debug` consomem exclusivamente `EventoDePartida` (tipo público) via `IEventBus`.
  - [ ] Testes: teste falha propositalmente se um tipo `internal` for exposto (mutante de verificação) e depois é corrigido para confirmar que o teste real está ativo.
- **Arquivos envolvidos:** `Tests/Architecture/EncapsulamentoTests.cs` (alterado — extensão do teste da Sprint 4)
- **Status:** ⬜ Pendente

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---------|-----------------|-----------|
  |         |                 |           |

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
  - [ ] Causa raiz das 6 falhas documentada explicitamente nesta sprint (hipótese de trabalho: distribuição de seed/derivação determinística no pool de candidatos — a confirmar).
  - [ ] Se a correção completa couber no orçamento da tarefa: os 6 testes de `Draft` passam a verde, sem regressão nas garantias já validadas (RN-16 a RN-19).
  - [ ] Se a causa raiz for mais complexa do que o orçamento permite: a tarefa entrega, no mínimo, o diagnóstico completo (causa raiz documentada + reprodução mínima) e a correção é **explicitamente re-registrada como débito para a Sprint 7** — nunca deixada implícita.
  - [ ] Qualquer alteração no `Draft` preserva a lição L1 (`governance/lessons.md`) — decisão da IA opera sobre o conjunto candidato do slot, nunca sobre o pool global.
- **Arquivos envolvidos:** `Draft/*.cs` (a determinar após diagnóstico), `Tests/Draft/*.cs`
- **Status:** ⬜ Pendente

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---------|-----------------|-----------|
  |         |                 |           |

---

#### Tarefa 6.12 — Débito Envelhecido: TeamIdentity/Season — Igualdade por Valor (3 testes falhando desde Sprint 3)

- **User Story:** Como **equipe de qualidade**, quero corrigir a igualdade estrutural de `TeamIdentity` (causa raiz já conhecida: `record struct` com campo `IReadOnlyDictionary` sem igualdade por valor real, `governance/lessons.md` L9), para fechar o débito envelhecido de 3 testes falhando desde a Sprint 3.
- **Rastreabilidade:** RN-30 (determinismo — testes de igualdade estrutural), débito registrado em `iteration_5.md`, item 2; causa raiz documentada em `governance/lessons.md` L9
- **Estimativa:** **P** (2 pontos) | Atribuição: Dev 1
- **Dependências:** Nenhuma nova — causa raiz já conhecida, esforço de correção é baixo
- **Critérios de Aceite:**
  - [ ] `TeamIdentity` implementa igualdade por valor real para o campo de dicionário (ex.: `IEquatable<TeamIdentity>` customizado que compara o conteúdo do dicionário, não a referência) — seguindo a mesma técnica recomendada em L9 (comparação campo a campo/comparador de conteúdo dedicado).
  - [ ] Os 3 testes de igualdade de `TeamIdentity` hoje falhando passam a verde.
  - [ ] Nenhuma regressão nos testes de `TeamIdentity`/`Season` já verdes.
  - [ ] Padrão de correção documentado como reutilizável para qualquer outro `record`/`record struct` do domínio com coleções mutáveis (aplicação prática de L9, evitando recorrência em módulos futuros).
- **Arquivos envolvidos:** `Season/TeamIdentity.cs` (alterado), `Tests/Season/TeamIdentityTests.cs` (ajustado se necessário)
- **Status:** ⬜ Pendente

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---------|-----------------|-----------|
  |         |                 |           |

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

- [ ] Todas as 15 tarefas implementadas e testadas
- [ ] `Stats` deriva `Classificacao`, `EstatisticaJogador`, `EstatisticaClube` e a estrutura base de `SeasonRecords` exclusivamente do log de `EventoDePartida` (RN-09) — nenhum acesso direto a `MatchState`
- [ ] `Debug` expõe candidatos/scores da Utility AI (RF-28) e produz log de eventos legível (RF-29)
- [ ] Teste de reflexão confirma que `MatchState` e tipos internos da Match Engine não são alcançáveis por `Stats` ou `Debug` (RN-06)
- [ ] Suite de testes determinísticos de replay verde: mesma seed + config + entradas → log de eventos idêntico (RN-30, NFR-04, ADR-008)
- [ ] Testes de replay sequencial vs. paralelo produzem o mesmo resultado agregado (ADR-005)
- [ ] Benchmark de rodada de 10 partidas ≤5s sem renderização, documentado com números medidos (NFR-01)
- [ ] Calibração de probabilidade concluída: `FoulDetector`, `OffsideDetector`, `PenaltyResolver` com os testes estatísticos verdes (débito Sprint 5 fechado)
- [ ] Débito envelhecido de `TeamIdentity`/`Season` fechado (igualdade por valor implementada, 3 testes verdes)
- [ ] Débito de `Draft` fechado **ou** formalmente re-registrado para Sprint 7 com causa raiz documentada (nunca deixado implícito)
- [ ] Código morto removido: `PenaltyResolver.DetectarArea` e parâmetro `atacaDireita` inerte
- [ ] `dotnet test` completo (sem filtro) 100% verde — **ou**, caso T6.11 (Draft) não seja concluída no orçamento, apenas essas falhas remanescentes são aceitáveis, desde que formalmente re-registradas como débito para Sprint 7
- [ ] Log de eventos é suficiente para reconstruir a narrativa completa de qualquer partida (NFR-05)
- [ ] Nenhum tipo interno de `Stats` ou `Debug` vaza indevidamente nem cria acoplamento com tipos `internal` da `MatchEngine`

## Débitos Técnicos

- [ ] Caso a Tarefa 6.11 (Draft) não seja concluída dentro do orçamento da sprint — Severidade: 🟠 — Tarefa: 6.11 — re-registrar explicitamente para Sprint 7, com causa raiz documentada nesta sprint como entrega mínima.
