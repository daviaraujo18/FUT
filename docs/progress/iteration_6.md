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
  - [ ] `EstatisticaJogador` agrega, por jogador: gols, assistências, cartões amarelos/vermelhos, faltas cometidas/sofridas, minutos jogados (considerando substituições, quando existirem a partir da Sprint 10).
  - [ ] `EstatisticaClube` agrega, por clube: gols pró/contra, finalizações, escanteios, faltas, posse aproximada (derivada de `Possession` nos eventos, não do estado bruto).
  - [ ] Ambas as agregações são recalculáveis a qualquer momento a partir do log completo (idempotência — rodar duas vezes sobre o mesmo log produz o mesmo resultado).
  - [ ] Testes: fixture de log com gols/cartões/faltas conhecidos produz estatísticas esperadas; recálculo duplicado é idempotente; jogador sem participação na partida não aparece com estatísticas fantasmas.
- **Arquivos envolvidos:** `Stats/EstatisticaJogador.cs` (novo), `Stats/EstatisticaClube.cs` (novo), `Stats/EstatisticaAggregator.cs` (novo)
- **Status:** ⬜ Pendente

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---------|-----------------|-----------|
  |         |                 |           |

---

#### Tarefa 6.3 — Stats: Estrutura Base de SeasonRecords (fundação, não finalização)

- **User Story:** Como **módulo Stats**, quero uma estrutura base de `SeasonRecords` (recordes de gols em uma partida, sequências de vitórias/invencibilidade, maior goleada) que possa ser incrementalmente atualizada partida a partida, para que a finalização completa na Sprint 9 (encerramento de temporada) reutilize essa fundação sem retrabalho estrutural.
- **Rastreabilidade:** RF-20, RN-09
- **Estimativa:** **M** (3 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefa 6.2 (EstatisticaJogador/Clube)
- **Critérios de Aceite:**
  - [ ] `SeasonRecords` é um tipo imutável/incremental que recebe o resultado de cada partida encerrada e atualiza recordes (maior goleada, sequência de vitórias, artilheiro parcial) sem precisar reprocessar temporadas anteriores.
  - [ ] Escopo explicitamente limitado a: estrutura de dados + atualização incremental. A finalização (exibição, ranking completo de fim de temporada) é escopo da Sprint 9 — **não implementar aqui**.
  - [ ] Testes: uma sequência de 3 partidas fictícias atualiza corretamente sequência de vitórias e maior goleada.
- **Arquivos envolvidos:** `Stats/SeasonRecords.cs` (novo)
- **Status:** ⬜ Pendente

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---------|-----------------|-----------|
  |         |                 |           |

---

### [DEBUG]

#### Tarefa 6.4 — Debug: Exposição de Candidatos e Scores da Utility AI (RF-28)

- **User Story:** Como **desenvolvedor/analista da partida**, quero que o módulo `Debug` exponha, para qualquer decisão de jogador, a lista completa de `AcaoCandidata` com seus scores e o fator vencedor (já publicados em `EventoDePartida.Metadata` desde a Sprint 5, Tarefa 5.2/5.12), para que qualquer decisão da IA possa ser inspecionada e justificada (RN-05, RF-28).
- **Rastreabilidade:** RF-28, RN-05
- **Estimativa:** **M** (3 pontos) | Atribuição: Dev 1
- **Dependências:** Sprint 5 (metadados de decisão já publicados via `modoDebug`)
- **Critérios de Aceite:**
  - [ ] `Debug` é um módulo separado, assinante **read-only** do `IEventBus` — nunca acessa `MatchState` diretamente.
  - [ ] `DebugInspector` (ou nome equivalente) consulta os metadados de `EventoDePartida` (`candidatos`, `acao_escolhida`, `score_vencedor`, `fatores_dominantes`, `atributo_chave`) e os expõe em formato consultável (ex.: por jogador, por tick, por tipo de ação).
  - [ ] Funciona apenas quando a partida foi executada com `modoDebug = true` — se `modoDebug = false`, o módulo Debug informa explicitamente a ausência de metadados (não falha silenciosamente).
  - [ ] Testes: dado um log com `modoDebug=true`, o `DebugInspector` recupera candidatos e score vencedor de uma decisão específica; com `modoDebug=false`, retorna indicação clara de dados indisponíveis.
- **Arquivos envolvidos:** `Debug/DebugInspector.cs` (novo), `Debug/IEventBusSubscriber.cs` (reuso do padrão de Stats)
- **Status:** ⬜ Pendente

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---------|-----------------|-----------|
  |         |                 |           |

---

#### Tarefa 6.5 — Debug: Log de Eventos Legível (RF-29)

- **User Story:** Como **desenvolvedor/analista da partida**, quero um log de eventos formatado de forma legível (narrativa cronológica: minuto, tipo de evento, jogadores envolvidos, placar corrente), para que qualquer partida simulada possa ser auditada sem precisar inspecionar a estrutura bruta de `EventoDePartida` (RF-29, NFR-05).
- **Rastreabilidade:** RF-29, NFR-05
- **Estimativa:** **P** (2 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefa 6.4 (módulo Debug já estruturado)
- **Critérios de Aceite:**
  - [ ] `EventLogFormatter` converte a lista de `EventoDePartida` em texto legível ordenado por tempo de jogo (formato: `[45' 1T] Gol — Jogador X (Clube Y) | Placar: 1x0`).
  - [ ] Cobre todos os tipos de evento existentes até a Sprint 5 (Gol, Falta, CartaoAmarelo, CartaoVermelho, Impedimento, Escanteio, Lateral, TiroDeMeta, Penalti, InicioProrrogacao, FimProrrogacao, InicioPenaltis, FimPenaltis, Defesa).
  - [ ] Testes: log fixture com eventos variados produz saída textual esperada, na ordem correta; evento desconhecido (enum futuro) não quebra o formatter — usa fallback genérico.
- **Arquivos envolvidos:** `Debug/EventLogFormatter.cs` (novo)
- **Status:** ⬜ Pendente

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---------|-----------------|-----------|
  |         |                 |           |

---

### [DETERMINISMO E PERFORMANCE]

#### Tarefa 6.6 — Suite de Testes Determinísticos: Replay (ADR-008, NFR-04)

- **User Story:** Como **equipe de qualidade**, quero uma suíte de testes que, dado o mesmo `matchSeed` + configuração + entradas, execute a mesma partida duas vezes e valide que o log de `EventoDePartida` é byte-a-byte idêntico entre as execuções, para garantir o determinismo total exigido pela arquitetura (RN-30, NFR-04, ADR-008).
- **Rastreabilidade:** RN-30, NFR-04
- **Estimativa:** **G** (5 pontos) | Atribuição: Dev 1
- **Dependências:** Sprint 5 (Match Engine completa e integrada)
- **Critérios de Aceite:**
  - [ ] Suite `DeterminismoReplayTests` roda N partidas completas (mínimo 20, seeds variados) duas vezes cada, comparando o log de eventos completo (não apenas o placar final).
  - [ ] Comparação de eventos usa a técnica correta para tipos com coleções não-value-equatable (`governance/lessons.md`, L9) — comparação campo a campo, nunca `Assert.Equal` direto em tipos com `Dictionary`.
  - [ ] Cobre cenários de mata-mata (prorrogação + pênaltis) para validar determinismo também nesses fluxos (Sprint 5, T5.9).
  - [ ] Testes: mesma seed → log idêntico; seeds diferentes → logs diferentes (controle negativo, evita falso positivo de suite que sempre passa).
- **Arquivos envolvidos:** `Tests/MatchEngine/DeterminismoReplayTests.cs` (novo ou extensão de `DeterminismoTests.cs` existente da Sprint 4)
- **Status:** ⬜ Pendente

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---------|-----------------|-----------|
  |         |                 |           |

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
  - [ ] Os testes hoje falhando em `FoulAndCardTests.cs` relacionados a calibração do `FoulDetector` (ver lista consolidada em `iteration_5.md`) passam a verde sem alterar a estrutura de detecção já corrigida nas rodadas 3-4 do Bug Finder (lado fixo do mandante).
  - [ ] Nenhuma regressão nos testes de `FoulDetector` já verdes (proximidade, agressividade, força, determinismo, segundo amarelo, vermelho direto).
  - [ ] Coeficientes ajustados são documentados (valores antes/depois) nas notas técnicas desta sprint, para rastreabilidade de tuning futuro.
  - [ ] `dotnet test` no escopo de `FoulAndCardTests.cs` 100% verde.
- **Arquivos envolvidos:** `MatchEngine/Rules/FoulDetector.cs` (alterado — apenas coeficientes/faixas), `Tests/MatchEngine/FoulAndCardTests.cs` (ajustado se necessário)
- **Status:** ⬜ Pendente

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---------|-----------------|-----------|
  |         |                 |           |

---

#### Tarefa 6.10b — Calibração: OffsideDetector (geometria/probabilidade de impedimento)

- **User Story:** Como **Match Engine**, quero que os testes de `OffsideDetector` (atacante atrás da linha defensiva, visitante atacando o lado invertido) convirjam com o resultado geométrico esperado, para eliminar o débito genuíno de calibração registrado ao final da Sprint 5.
- **Rastreabilidade:** RF-18, RN-01 — débito registrado em `iteration_5.md`, item 1
- **Estimativa:** **M** (3 pontos) | Atribuição: Dev 1
- **Dependências:** Nenhuma nova
- **Critérios de Aceite:**
  - [ ] Os 3 testes de `OffsideDetectorTests` hoje falhando (`Offside_AtacanteAtrasDaLinhaDefensiva_Impedido`, `Offside_AtacanteVisitanteAtrasDefesaMandante_Impedido`, `RulesEngine_Impedimento_GeraEventoEAtualizaEstado`) passam a verde.
  - [ ] A correção preserva a semântica de direção de ataque já corrigida na Sprint 5 (mandante/visitante, 1º/2º tempo).
  - [ ] Nenhuma regressão nos demais testes de `OffsideDetector` já verdes.
- **Arquivos envolvidos:** `MatchEngine/Rules/OffsideDetector.cs` (alterado), `Tests/MatchEngine/OffsideDetectorTests.cs` (ajustado se necessário)
- **Status:** ⬜ Pendente

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---------|-----------------|-----------|
  |         |                 |           |

---

#### Tarefa 6.10c — Calibração: PenaltyResolver (probabilidade de conversão de pênalti)

- **User Story:** Como **Match Engine**, quero que os testes estatísticos de `PenaltyResolver` (cobrança vs. goleiro, faixas esperadas de conversão) convirjam com o resultado esperado, para eliminar o débito genuíno de calibração registrado ao final da Sprint 5.
- **Rastreabilidade:** RF-18, RN-01, RN-04, RN-29 — débito registrado em `iteration_5.md`, item 1
- **Estimativa:** **M** (3 pontos) | Atribuição: Dev 1
- **Dependências:** Nenhuma nova
- **Critérios de Aceite:**
  - [ ] Os 3 testes de integração `ProcessarFalta_*` hoje falhando por calibração do `PenaltyResolver` (ver `iteration_5.md`, T5.9 nota de status) passam a verde.
  - [ ] A correção não reintroduz a suposição de "lado fixo do mandante" já corrigida nas rodadas 3-4 do Bug Finder da Sprint 5.
  - [ ] Nenhuma regressão nos testes de `PenaltyResolver` já verdes (EstaNaArea, determinismo, gol/rebote/fora).
- **Arquivos envolvidos:** `MatchEngine/Rules/PenaltyResolver.cs` (alterado — apenas coeficientes), `Tests/MatchEngine/PenaltyResolverTests.cs` (ajustado se necessário)
- **Status:** ⬜ Pendente

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---------|-----------------|-----------|
  |         |                 |           |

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
  - [ ] `PenaltyResolver.DetectarArea` é removido (confirmado que não é chamado por nenhum caminho em `src/` nem exercitado por `tests/`, conforme achado do Bug Finder Round 5).
  - [ ] O parâmetro `atacaDireita` é removido da assinatura de `ExecutarCobranca` (ou passa a ser efetivamente usado, apenas se uma necessidade real surgir durante a calibração das Tarefas 6.10a-c — a remoção é a opção padrão).
  - [ ] `dotnet build` e `dotnet test` sem regressões após a remoção.
  - [ ] Nenhum comportamento observável de `PenaltyResolver` muda (a lógica correta de lado já é resolvida a montante em `RulesEngine.ProcessarFalta`, conforme confirmado em `iteration_5.md`).
- **Arquivos envolvidos:** `MatchEngine/Rules/PenaltyResolver.cs` (alterado — remoção)
- **Status:** ⬜ Pendente

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---------|-----------------|-----------|
  |         |                 |           |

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
